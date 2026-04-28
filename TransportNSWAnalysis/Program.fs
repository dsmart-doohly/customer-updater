// For more information see https://aka.ms/fsharp-console-apps
open System
open FSharp.Data

[<Literal>]
let SydFerriesCalendar = __SOURCE_DIRECTORY__ + "/feeds/sydneyferries/calendar.txt"

[<EntryPoint>]
let main _ =
    let csv = CsvFile.Load(SydFerriesCalendar, hasHeaders = true).Cache()
    
    let headers = csv.Headers |> Option.defaultValue [||]
    let now = DateTime.Now
    csv.Rows
    |> Seq.filter (fun row ->
            let startDate = row.["start_date"] |> fun s -> DateTime.ParseExact(s, "yyyyMMdd", null)
            let endDate = row.["end_date"] |> fun s -> DateTime.ParseExact(s, "yyyyMMdd", null).AddHours(23).AddMinutes(59).AddSeconds(59)
            now >= startDate && now < endDate && row.["service_id"].StartsWith("ML") && row.["service_id"].Contains("-IN") && row.["friday"] = "1"
        )
    |> Seq.iter (fun row ->
            printfn "Row: %A" row
        )

    // row.Columns
    // |> Seq.iter (fun col -> printfn "Column: %s" col))

    // headers
    // |> Array.iter (printfn "Header: %s")
    
    0