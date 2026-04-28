open System
open FSharp.Data
open FSharp.Data.Sql.Common
open FSharp.Data.Sql.PostgreSql
open Npgsql
// open Npgsql.PostgresTypes

// do NpgsqlConnection.GlobalTypeMapper.UseNetTopologySuite() |> ignore

[<Literal>]
let CsvPath = __SOURCE_DIRECTORY__ + "/Mobil_Devices_Tags.csv" // Local path to the CSV file

let [<Literal>] dbVendor = DatabaseProviderTypes.POSTGRESQL
let [<Literal>] connString = "Host=localhost;Port=5432;Database=doohly-local;Username=postgres;Password=postgres;SearchPath=public"
let [<Literal>] resPath = __SOURCE_DIRECTORY__ + @"/bin/Debug/net9.0/Npgsql.dll"
// let [<Literal>] resolutionPath = __SOURCE_DIRECTORY__ + @"/bin/Debug/net9.0/Npgsql.NetTopologySuite.dll;" + __SOURCE_DIRECTORY__ + @"/bin/Debug/net9.0/NetTopologySuite.dll"  // Use semicolons to separate multiple paths
let [<Literal>] indivAmount = 1000
let [<Literal>] useOptTypes  = NullableColumnType.OPTION
let [<Literal>] owner = "public"

type sql =
    SqlDataProvider<
        dbVendor,
        connString,
        "",         //ConnectionNameString can be left empty
        resPath,
        indivAmount,
        useOptTypes,
        owner>

let csv = CsvFile.Load(CsvPath, hasHeaders = true).Cache()

let db = sql.GetDataContext()

db.Public.DeviceView
|> Seq.iter (fun device -> printfn "Device: %s : %s : %s : %s" (device.Id.Value.ToString()) (device.Name.Value.ToString()) (device.Variant.Value.ToString()) (device.GeoLocation.Value.ToString()))

db.Public.DeviceTag
|> Seq.iter (fun tagMapping -> printfn "Device Tag: %s" (tagMapping.Id.ToString()))

// let query = "SELECT id, name, geolocation::text AS geolocation FROM public.device"
let results =
    query {
        for device in db.Public.DeviceTag do
            select(device.Id, device.DeviceId, device.TagId)
    }
    |> Seq.toList

results
|> List.iter (fun (id, deviceId, tagId) ->
    printfn "DeviceTag ID: %s, Device ID: %s, Tag ID: %s" (id.ToString()) (deviceId.ToString()) (tagId.ToString()))

let headers = csv.Headers |> Option.defaultValue [||]
// headers
// |> Array.iter (printfn "Header: %s")

0