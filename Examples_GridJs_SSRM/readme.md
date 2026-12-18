# Load a Large Spreadsheet with GridJs and the Server-Side Row Model (SSRM)

## Introduction

This example shows how to open a **large worksheet** in the browser without shipping the whole sheet to the client.

Normally `Aspose.Cells.GridJs` serializes an entire worksheet into one JSON payload. That is fine for a few hundred rows and becomes the bottleneck for tens of thousands: the first request grows, the browser keeps every cell in memory, and scrolling and searching stall.

With the **Server-Side Row Model (SSRM)** enabled, GridJs instead serves the sheet as **gzip-compressed row blocks** of a fixed size. The client keeps only the blocks around its viewport, asks the server for more as the user scrolls, runs search on the server, and receives the sheet's raster drawings (pictures, shapes, the sheet background) as a separate bundle that is mounted when an anchor scrolls into view; charts ride along inside the sheet metadata.

The demo is a **.NET 6 MVC** application using:

- `Aspose.Cells.GridJs` **26.12** on the server, which already exposes every SSRM endpoint on `GridJsControllerBase`.
- `gridjs-spreadsheet` **26.12 or newer** on the client, which already implements the block, search and drawing-bundle protocol.

**No custom SSRM code is required in either the controller or the client** — the demo only turns the feature on, sets the workbook read-only and points the client at the routes. The page pulls the UI straight from unpkg, so there is nothing to build.

## What this demo shows

The sample workbook `wwwroot/files/ssrm-drawings-assets.xlsx` is committed, so the demo starts on the first run. Its four sheets cover both serving paths and the drawing cases that matter — see [the sample workbook](#the-sample-workbook) for the per-sheet breakdown.

| | |
|---|---|
| Row blocks | `BigSSRM` holds 45 000 rows and is served in 225 gzipped blocks of 200 |
| Whole-sheet fallback | `SmallNormal` has 5 rows, below the activation threshold, so it stays on the regular path |
| Server search | the search box runs against `SsrmSearch`, over rows the client has never received |
| Drawing bundle | pictures arrive as a zip fetched once per generation and mount when their anchor scrolls into view |
| Charts | carried by the sheet metadata instead of the bundle |
| Read-only mode | SSRM owns the workbook, so the client is constructed with `mode: 'read'` |

## Project layout

Only these files are specific to SSRM; the rest is a standard ASP.NET Core MVC application.

```
Examples_GridJs_SSRM/
├── Program.cs                              SSRM switch, license, shutdown hook
├── Controllers/GridJsController.cs         LoadSpreadsheet on the streaming path
├── Views/Home/Index.cshtml                 launcher
├── Views/GridJs/Index.cshtml               the page: <script> tags and the CDN build
├── wwwroot/js/gridjs-demo.js               client wiring, including the ssrm option block
├── wwwroot/files/ssrm-drawings-assets.xlsx the committed sample workbook
└── images/mvc-project-structure.png
```

## Run the demo locally

Requirements: a .NET 6 SDK or newer, and nothing else.

```bash
dotnet run --launch-profile http
```

| Example | URL |
|---|---|
| Launcher | `http://127.0.0.1:5079/` |
| Spreadsheet | `http://127.0.0.1:5079/GridJs/Index` |

Set `ASPNETCORE_URLS` to move the port. The browser build of `gridjs-spreadsheet` is fetched from unpkg,
so there is no Node.js, no npm and no bundler anywhere in this example.

### About the license

GridJs runs on the Aspose.Cells API, so the demo loads an Aspose.Cells license at startup. It checks `ASPOSE_LICENSE_PATH`, then `/app/license` (the Docker path), then any `*.lic` file next to the project. The file name itself is arbitrary, only the `.lic` extension is conventional. **No license file ships with this example**: point the variable at a copy that stays outside the repository, as in `ASPOSE_LICENSE_PATH=/secure/Aspose.Cells.lic dotnet run`, or drop one next to the project locally. `*.lic` and `license` are git-ignored and docker-ignored, so a license never reaches the repository or an image.

Without a license, Aspose.Cells inserts an extra *Evaluation Warning* worksheet. That sheet becomes the selected tab, and the workbook you see is no longer the one the demo describes.

## Run with Docker

`Dockerfile` and `compose.yaml` publish the ASP.NET Core application into one runtime image; the .NET SDK is only used in the build stage.

```bash
docker compose up --build
```

Open `http://localhost:8080`, and set `GRIDJS_DOTNET_PORT` to move the port. No license is baked into the image: `*.lic` and `license` are docker-ignored. To run the container licensed, bind-mount one onto the path the app checks, for instance `-v /secure/Aspose.Cells.lic:/app/license:ro`; without it the demo still runs and simply carries the evaluation sheet.

The SSRM block cache lives in `/app/App_Data/GridJsCache`, exposed as a named volume so rebuilt images do not discard generated blocks.

## How SSRM is switched on

### 1. Set the block row size

`GridJsOptions.Ssrm` is copied onto the GridJs `Config` when `GridJsService` is constructed, so the option belongs in the DI registration:

```csharp
builder.Services.Configure<GridJsOptions>(options =>
{
    options.FileCacheDirectory = gridJsCacheDirectory;
    options.BaseRouteName = "/GridJs";
    options.Ssrm.BlockRowSize = 200;
});
```

`BlockRowSize` is both the block size and the activation threshold. `SsrmOptions.MinBlockRowSize` is **200**, so any value below it is ignored and every sheet keeps the regular whole-sheet path. A sheet only qualifies when its row count reaches the block size:

| Condition | Result |
|---|---|
| `BlockRowSize < 200` | SSRM off for the whole application |
| `maxDataRow + 1 < BlockRowSize` | that sheet stays on the whole-sheet path |
| both satisfied and the workbook is loaded through the streaming call | the sheet is marked `"ssrm": true` |

### 2. Serve the workbook through the streaming call

SSRM metadata is only emitted on the streaming envelope. `LoadSpreadsheet` must call `DetailStreamJsonWithUid`, not the string-returning variant:

```csharp
Response.ContentType = "text/plain; charset=utf-8";
_gridJsService.DetailStreamJsonWithUid(Response.Body, fullFilePath, uid);
return new EmptyResult();
```

GridJs writes that stream synchronously, which Kestrel and the IIS in-process handler refuse by default, so both are relaxed at startup:

```csharp
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AllowSynchronousIO = true);
builder.Services.Configure<IISServerOptions>(iis => iis.AllowSynchronousIO = true);
```

### 3. Stop the builder workers on shutdown

SSRM builds blocks on a background worker per open workbook and keeps it alive for a while. Shutting it down on application stop releases those workers and their temporary block files immediately:

```csharp
app.Lifetime.ApplicationStopping.Register(() => SsrmEngine.GetOrCreate().Shutdown());
```

### 4. Nothing else

`GridJsController` derives from `GridJsControllerBase`, which already carries the SSRM actions. The demo adds no endpoints of its own.

## The sample workbook

`wwwroot/files/ssrm-drawings-assets.xlsx` is committed to the repository and opened as-is: nothing is generated, and the demo works on a machine with no write access outside the SSRM cache.

The file exists to exercise the boundaries of the feature rather than to look like a business report:

| Sheet | Rows | Why it is there |
|---|---|---|
| `BigSSRM` | 45 000 | well past the 200-row threshold, so blocks, demand injection and server search all get used; one of its two pictures sits at row 5 999, which no first screen can reach |
| `SmallNormal` | 5 | under the threshold, so the same workbook still shows the whole-sheet response next to the block traffic |
| `ChartOnly` | 300 | a chart is served from the metadata `spec`, not from the bundle, so `SsrmBundle` answers 404 for this sheet |
| `RefImage` | 300 | two pictures built from the same image bytes, which the bundle writes once |

Point the client at another workbook by editing the `filename` constant in `wwwroot/js/gridjs-demo.js`, or by calling `LoadSpreadsheet?filename=<name>.xlsx` directly. A sheet needs 200 data rows to qualify, so any workbook works as an SSRM subject once it is large enough.

## Client wiring

The page does three things.

### 1. Open the sheet in read mode and pass the SSRM endpoints

```js
const option = {
    // SSRM is served read-only: the legacy write path refuses the workbook.
    mode: 'read',
    updateMode: 'server',
    updateUrl: '/GridJs/UpdateCell',
    local: 'en',
    loadingGif: '/image/loading.gif',
    ssrm: {
        initUrl:   '/GridJs/SsrmInit',
        blockUrl:  '/GridJs/SsrmBlock',
        statusUrl: '/GridJs/SsrmGenerationStatus',
        searchUrl: '/GridJs/SsrmSearch',
        bundleUrl: '/GridJs/SsrmBundle',
        overscan: 1,          // extra blocks loaded around the viewport
        concurrency: 4,       // parallel block requests
        cacheBlocks: 40,      // blocks kept in memory on the client
        debounce: 80          // scroll settling time in milliseconds
    }
};
```

`ssrm` is the whole API: there is no `enable` flag and no batch URL. Leaving the block out makes the client fall back to `/GridJs2/Ssrm*`, which does not exist in this application.

`loadingGif` must come from the options — the client resolves it while constructing the spreadsheet, so setting it later through `setImageInfo` is already too late and produces a request for `content/img/updating.gif` relative to the page.

### 2. Hand `loadData` the whole envelope

```js
xs = x_spreadsheet('#gridjs-demo-uid', option);
xs.setImageInfo(imageUrl, imageUploadUrl1, imageUploadUrl2, imageCopyUrl, 1000, '/image/loading.gif');
xs.setFileDownloadInfo(fileDownloadUrl);
xs.setOleDownloadInfo(oleDownloadUrl);
xs.setLazyLoadingUrl(lazyLoadingUrl);
xs.loadData(jsondata, activeSheetName);
xs.setUniqueId(jsondata.uniqueid);
xs.setFileName(filename);
```

For an SSRM workbook the client reads the **root** `uniqueid` to key its block requests, so `loadData` takes the envelope, not `jsondata.data`. Passing only the sheets throws `SSRM envelope requires a non-empty root uniqueid`.

### 3. Know the sheet identifier

Every SSRM request carries `sheetId`, and the server resolves it as `"s" + sheetIndex` — `s0` for the first sheet, `s1` for the second. A sheet *name* or a plain index is rejected.

### 4. Leave the CDN tag unpinned

The page loads the UI from the default unpkg build:

```html
<link rel="stylesheet" href="https://unpkg.com/gridjs-spreadsheet/xspreadsheet.css" />
<script src="https://unpkg.com/gridjs-spreadsheet/xspreadsheet.js"></script>
```

`gridjs-spreadsheet` has carried the `ssrm` options since 26.12, so the tag needs no version suffix.

## Endpoint reference

| Action | Method | Parameters | Response |
|---|---|---|---|
| `/GridJs/LoadSpreadsheet` | GET | `filename`, `uid` | `text/plain` JSON envelope; qualifying sheets carry `"ssrm": true` and the first block |
| `/GridJs/SsrmInit` | POST | form: `uid`, `sheetId`, `locale` | JSON: `generationId`, `sourceRevision`, `dataVersion`, `metadataVersion`, `blockRowSize`, `rowCount`, `totalBlocks`, `metadata` |
| `/GridJs/SsrmBlock` | GET | `uid`, `sheetId`, `generationId`, `blockIdx` | `application/json`, `Content-Encoding: gzip`, plus `X-Ssrm-Generation`, `X-Ssrm-Current-Generation`, `X-Ssrm-Data-Version`, `X-Ssrm-Metadata-Version` |
| `/GridJs/SsrmBundle` | GET | `uid`, `sheetId`, `generationId` | `application/zip`: `p.<id>.<tick>` pictures, `s.<id>.<tick>` shapes, `bg_<tick>` sheet background; **404 with an empty body** when the sheet has no raster drawing, which happens on a chart-only sheet |
| `/GridJs/SsrmGenerationStatus` | GET | `uid`, `sheetId` | JSON: `activeWorkbookHolders`, `maxActiveBuilders`, `blocksGenerated`, `blocksCopied`, `demandInjected`, `generationsCreated`, per-`builder` and per-`generation` state |
| `/GridJs/SsrmSearch` | POST | form: `uid`, `sheetId`, `generationId`, `query` | JSON: `total`, `returned`, `truncated`, `sheets[]`, `matches[]` where each match is `{sheetId, ri, ci, text, hit}` |

`metadata` from `SsrmInit` is what the client renders around the blocks: `colCount`, `cols`, `styles`, `stylesChecksum`, `merges`, `freezeRows`, `drawings` and, when the sheet sets one, `bgimage`. `drawings` is a wrapper — `{count, truncated, bundle, items[]}` — and every item carries its `type` (`Picture`, `TextBox`, `Oval`, `Chart`), its `kind` (`picture`, `shape`, `chart`), its cell anchor and its pixel box, so the client knows which block must be loaded before it mounts the object. A picture or shape item also carries the `tick` that names its entry inside the bundle, while identical image bytes are written once; a chart item has no `tick` but a `spec` object holding the whole chart model, so charts never need the zip. The client renders a chart from that `spec` and paints it onto the drawing layer, which is why the `ChartOnly` sheet displays its chart while `SsrmBundle` answers 404 for it.

`GridJsControllerBase` maps the engine exceptions onto these statuses, and all three demo packages
behave the same way:

| Situation | Status | Body |
|---|---|---|
| `uid` or `sheetId` missing, or a `sheetId` that is not `"s" + index` | 400 | empty |
| `blockIdx` outside `0 .. totalBlocks-1` | 400 | empty |
| `SsrmBlock` for a generation the server no longer holds | 404 | empty |
| `SsrmBundle` for a sheet with no picture or shape to serve | 404 | empty |
| `SsrmBundle` for a superseded generation | 409 | `{"error":"stale generation","currentGenerationId":"g-…"}` |
| `SsrmSearch` for a superseded generation | 409 | the normal result with `stale: true` and `currentGenerationId` |
| the builder queue is full | 429 | empty |

## Checking that SSRM is actually on

Open the Razor page and look at the Network tab. A workbook on the regular path produces one `LoadSpreadsheet` response containing everything. An SSRM workbook produces:

1. `LoadSpreadsheet` — small, because it carries only the metadata and the first block.
2. `SsrmBundle` — the drawing zip, fetched once per generation.
3. `SsrmBlock?...&blockIdx=N` — a handful per scroll, gzipped.

Or from the command line:

```bash
curl -s "http://127.0.0.1:5079/GridJs/LoadSpreadsheet?filename=ssrm-drawings-assets.xlsx&uid=$(uuidgen)" -o load.json
# BigSSRM, ChartOnly and RefImage must read "ssrm": true, SmallNormal must not,
# and the root must carry a uniqueid

curl -s -X POST http://127.0.0.1:5079/GridJs/SsrmInit \
     -d "uid=<uniqueid>&sheetId=s0&locale=en"
# expect blockRowSize 200, rowCount 45000, totalBlocks 225 and four drawing items

curl -s -D - -o block.json "http://127.0.0.1:5079/GridJs/SsrmBlock?uid=<uniqueid>&sheetId=s0&generationId=<generationId>&blockIdx=3"
# expect Content-Encoding: gzip, the four X-Ssrm-* headers, and 200 rows starting at row 600

curl -s -X POST http://127.0.0.1:5079/GridJs/SsrmSearch \
     -d "uid=<uniqueid>&sheetId=s0&generationId=<generationId>&query=s1r601c1"
# expect one match at ri 600, ci 0, in a block the client never requested
```

## Common issues and tips

| Symptom | Cause |
|---|---|
| One large `LoadSpreadsheet` response, no `SsrmBlock` traffic | `BlockRowSize` is below 200, the sheet has fewer rows than the block size, or the workbook was served by the non-streaming call |
| `SsrmInit` returns **400** | `uid` or `sheetId` was not sent as form fields, or `sheetId` is not `"s" + index` |
| `SsrmInit` returns **500** | no workbook is loaded under that `uid` — the engine throws before the action's `catch` clauses can classify it |
| `SsrmBlock` returns **404** | the client held a stale `generationId`, usually after an edit changed the sheet |
| `SsrmBundle` returns **404** on a sheet that is otherwise fine | the sheet has no picture or shape to serve, so there is no zip; charts come from the metadata and need no bundle |
| `Ssrm envelope requires a non-empty root uniqueid` | `loadData` was given the sheets array instead of the whole envelope |
| `System.InvalidOperationException: Synchronous operations are disallowed` | `AllowSynchronousIO` is not set for Kestrel or IIS |
| An extra *Evaluation Warning* tab and the wrong active sheet | no Aspose.Cells license was found at startup |
| `content/img/updating.gif` 404 | `loadingGif` was not supplied in the client options |
| Drawings never appear | the workbook has no objects anchored below the first screen, or the bundle request failed — check the `SsrmBundle` entry |

## Known limitations in 26.12

**An SSRM workbook is read-only.** The legacy write path refuses any workbook the SSRM engine owns,
including its small non-SSRM sheets:

```
POST /GridJs/UpdateCell  ->  200
{"Error":"Workbook '…' is owned by SSRM; use SsrmApplyOperationsAsync."}
```

`SsrmApplyOperationsAsync` is on `IGridJsService`, and there is no HTTP action or client entry point for
it in this version, so the option object sets `mode: 'read'`. Without it the UI looks editable, the first
keystroke posts to `UpdateCell`, and the message above is what the `updateCellError` handler receives.

## Demo and source code

The `Examples_GridJs_SSRM` folder holds the complete source. Browse it on GitHub alongside the [Simple](../Examples_GridJs_Simple), [feature-rich](../Examples_GridJs) and [Redaction](../Examples_GridJs_Redaction) examples.

## Additional Resources

- [Product Page](https://products.aspose.com/cells/net)
- [Docs](https://docs.aspose.com/cells/net/ui-components/)
- [API Reference](https://apireference.aspose.com/cells/net)
- [Free Support](https://forum.aspose.com/c/cells)
- [Temporary License](https://purchase.aspose.com/temporary-license)
