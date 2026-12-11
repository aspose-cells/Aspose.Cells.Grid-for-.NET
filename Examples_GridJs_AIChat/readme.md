# GridJS AI Chat for .NET

This ASP.NET Core example adds Excel AI to the GridJS workbook editor. The chat controller checks the workbook UID, forwards chat requests to a Chat Completions service, and returns the model response. GridJS runs workbook tools in the browser and uses the example's existing update route to write changes.

## Requirements

- Use the .NET 6 SDK or a newer SDK that can build .NET 6 projects, and install the ASP.NET Core 6 runtime to run the main example.
- The example restores `Aspose.Cells` and `Aspose.Cells.GridJs` 26.12.0 from NuGet.
- Use the `gridjs-spreadsheet` browser script and stylesheet from the same version, 26.12.0 or later. The example's CDN URLs load the latest published version. If npm still serves an earlier version, the workbook editor can load but Excel AI requires a newer client. If you already have a compatible build, put its script, stylesheet, and companion assets under `wwwroot/xspread/local-gridjs` and point both workbook pages to `./local-gridjs/xspreadsheet.js` and `./local-gridjs/xspreadsheet.css`.

## Configure and run

1. In `appsettings.json`, set `GridJsChat:ModelUrl` to the full Chat Completions endpoint and `GridJsChat:Model` to a model that supports tool calling.
2. If the service requires a bearer key, set the `GridJsChat__ApiKey` environment variable or use .NET User Secrets for development.

   ```sh
   dotnet user-secrets set "GridJsChat:ApiKey" "YOUR_MODEL_API_KEY" --project gridjs-demo-.net6.csproj
   ```

3. Run the app from this example directory.

   ```sh
   dotnet run --project gridjs-demo-.net6.csproj --launch-profile gridjs_demo_.netcore
   ```

4. Open `https://localhost:5001/` and load `SampleExcel.xlsx`. Click **Excel AI** and ask for the displayed value of a known cell. When a reply includes a table, use **Write to new sheet at A1** and reload the workbook to verify the saved values.

For image questions, set `GridJsChat:EnableImageUnderstanding` to `true`, optionally set `GridJsChat:VisionModel` to a separate image-capable model at the same endpoint, and restart the app. The panel supports PNG and JPEG files up to 4 MiB.

The repository also includes `gridjs-demo-.netcore.csproj` for older .NET Core 3.1 environments. Use `gridjs-demo-.net6.csproj` for the walkthrough above.

## Browser test results

The screenshots use the public .NET 26.12.0 packages, a compatible AI Chat browser build, and a local simulated model.

### Workbook tool call

Excel AI reads `Sheet4!B2` and reports its displayed value, `33`.

![Excel AI shows that Sheet4 B2 displays 33 and lists the workbook read in the analysis steps](screenshots/01-workbook-tool.png)

### Write a reply table to the workbook

GridJS writes the table to `Chat 1!A1:B2`. Reloading the workbook preserves the written value.

![The reply table is written to Chat 1 A1 through B2](screenshots/02-table-writeback.png)

### Ask a question about an image

The simulated vision model returns a `$42.00` order total from the test receipt, and the chat reply includes the evidence.

![Excel AI shows the attached test receipt and the image question result](screenshots/03-image-question.png)
