open System
open FSharp.Data

[<Literal>]
let CsvPath = __SOURCE_DIRECTORY__ + "/Mobil_Devices_Tags.csv" // Local path to the CSV file

[<EntryPoint>]
let main _ =
    let csv = CsvFile.Load(CsvPath, hasHeaders = true).Cache()

    let headers = csv.Headers |> Option.defaultValue [||]

    let tryParseTagHeader (h: string) =
        if h.StartsWith("Tag ", StringComparison.Ordinal) then
            match Int32.TryParse(h.Substring(4)) with
            | true, n when n >= 1 && n <= 90 -> Some n
            | _ -> None
        else
            None

    // Map Tag N -> its column index, keep order by tag number
    let tagIndices =
        headers
        |> Array.indexed
        |> Array.choose (fun (i, h) -> tryParseTagHeader h |> Option.map (fun n -> n, i))
        |> Array.sortBy fst
        |> Array.map snd
        
    // Collect all non-empty tag values across all rows and tag columns
    let uniqueTags =
        csv.Rows
        |> Seq.collect (fun row ->
            tagIndices
            |> Seq.choose (fun idx ->
                if idx < row.Columns.Length then
                    let v = row.Columns.[idx]
                    if String.IsNullOrWhiteSpace v then None else Some(v.Trim())
                else None))
        |> Set.ofSeq

    // Print the unique set of tags
    printfn "Unique tags (%d):" uniqueTags.Count
    uniqueTags
    |> Set.toList
    |> List.sort
    |> List.iter (printf "\'%s\', ")
    
    let deviceIds =
        csv.Rows
        |> Seq.choose (fun row ->
               let v = row.Columns.[1]
               if String.IsNullOrWhiteSpace v then
                   None
               else
                   Some(v.Trim())
             )
        |> Set.ofSeq
    
    let deviceInIds =
        deviceIds
        |> Seq.map (fun id -> $"\'{id}\'")
        |> String.concat ", "

    printfn $"delete from device_tag dt where dt.\"deviceId\" in (%s{deviceInIds});"
    printfn $"select id, \"spaceId\", name, \"deletedAt\" from device d where d.id in (%s{deviceInIds});"
    
    printfn "Device Count: %d" deviceIds.Count
    csv.Rows
    |> Seq.iter (fun row ->
            // Tags for this device...
            let tagsForDevice: string =
                tagIndices
                |> Seq.choose (fun idx ->
                    match row.Columns.[idx] with
                    | null | "" -> None
                    | v when String.IsNullOrWhiteSpace v -> None
                    | v -> Some(v.Trim()))
                |> Seq.map (fun str -> $"\'{str}\'")
                |> Set.ofSeq
                |> String.concat ", "
            
            let devId = row.Columns.[1].Trim()
                
            let addTagsStatement = $"""
insert into device_tag ("deviceId", "tagId", "createdAt", "updatedAt")
select
  '{devId}' "deviceId",
  tg.id "tagId",
  now() "createdAt",
  now() "updatedAt"
  from tag tg
where tg.id in 
  (select id from tag t
   where t.name in ({tagsForDevice}))
and "spaceId" = '93ce0526-9180-4a3a-a9e4-8984e0cf550a';
"""
            printfn "%s\n" (addTagsStatement.Trim())
        )
    
    0