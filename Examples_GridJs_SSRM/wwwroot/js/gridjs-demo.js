/* wwwroot/js/gridjs-demo.js
   --------------------------------------------------------------
   Step‑by‑step script that:
   1. Generates a UUID for the session.
   2. Requests workbook JSON from the server.
   3. Loads the JSON into GridJs Spreadsheet.
   4. Configures server‑side update mode and image handling URLs.
   -------------------------------------------------------------- */
// Utility: generate a RFC4122 version‑4 UUID
function generateUUID() {
    // Simplified but sufficient for demo purposes
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) {
        const r = Math.random() * 16 | 0,
              v = c === 'x' ? r : (r & 0x3 | 0x8);
        return v.toString(16);
    });
}
// ----------------------------------------------------------------
// Configuration constants – match the routes defined in GridJsController
// ----------------------------------------------------------------
const queryJsonUrl   = "/GridJs/LoadSpreadsheet";
const updateUrl      = "/GridJs/UpdateCell";
const fileDownloadUrl = "/GridJs/Download";
const oleDownloadUrl  = "/GridJs/Ole";
const imageUrl        = "/GridJs/ImageUrl";
const imageUploadUrl1 = "/GridJs/AddImage";
const imageUploadUrl2 = "/GridJs/AddImageByURL";
const imageCopyUrl    = "/GridJs/CopyImage";
const lazyLoadingUrl  = "/GridJs/LazyLoadingStreamJson";
// ----------------------------------------------------------------
// SSRM endpoints – served by GridJsControllerBase, so no controller code
// is needed for them. They are reached through the same /GridJs base
// route as the actions above.
// ----------------------------------------------------------------
const ssrmInitUrl   = "/GridJs/SsrmInit";
const ssrmBlockUrl  = "/GridJs/SsrmBlock";
const ssrmStatusUrl = "/GridJs/SsrmGenerationStatus";
const ssrmSearchUrl = "/GridJs/SsrmSearch";
const ssrmBundleUrl = "/GridJs/SsrmBundle";
// Global GridJs instance
let xs = null;
// ----------------------------------------------------------------
// Main entry point – called when the page finishes loading
// ----------------------------------------------------------------
$(function () {
    const uid = generateUUID();               // Unique session identifier
    const filename = "ssrm-drawings-assets.xlsx";  // Committed sample under wwwroot/files
    // Build the request URL with query string parameters
    const requestUrl = `${queryJsonUrl}?filename=${encodeURIComponent(filename)}&uid=${uid}`;
    // ----------------------------------------------------------------
    // 1️⃣ AJAX request: obtain workbook JSON from the server
    // ----------------------------------------------------------------
    $.ajax({
        url: requestUrl,
        method: "GET",
        dataType: "text",          // Server returns plain text (JSON string)
        success: function (responseJsonString) {
            const jsonData = JSON.parse(responseJsonString);
            loadWithOption(jsonData);
        },
        error: function (xhr, status, err) {
            console.error("Failed to load workbook JSON:", err);
        }
    });
});
/**
 * Loads the JSON data into the GridJs UI and applies the required options.
 * @param {Object} jsondata – The deserialized JSON object returned by the server.
 */
function loadWithOption(jsondata) {
    // ----------------------------------------------------------------
    // 2️⃣ Define GridJs load options
    // ----------------------------------------------------------------
    const option = {
        // SSRM is served read-only: the legacy write path refuses any workbook the
        // SSRM engine owns, so the client is constructed in read mode instead of
        // letting a keystroke reach UpdateCell.
        mode: 'read',
        // Server‑side update endpoint, kept for the non‑SSRM fallback path
        updateMode: 'server',
        updateUrl: updateUrl,
        // UI language (change as needed)
        local: 'en',
        // The indicator is resolved when the spreadsheet is constructed, so it has
        // to come from the options; setImageInfo alone is already too late.
        loadingGif: '/image/loading.gif',
        // -----------------------------------------------------------------
        // SSRM: the workbook JSON returned by LoadSpreadsheet carries the
        // ssrm flags and the first block, so the UI keeps asking for row
        // blocks while the visitor scrolls instead of holding 20 000 rows.
        // -----------------------------------------------------------------
        ssrm: {
            initUrl: ssrmInitUrl,
            blockUrl: ssrmBlockUrl,
            statusUrl: ssrmStatusUrl,
            searchUrl: ssrmSearchUrl,
            bundleUrl: ssrmBundleUrl,
            overscan: 1,          // extra blocks loaded around the viewport
            concurrency: 4,       // parallel block requests
            cacheBlocks: 40,      // blocks kept in memory on the client
            debounce: 80          // scroll settling time in milliseconds
        }
    };
    // Clean any previous instance
    $('#gridjs-demo-uid').empty();
    // The whole payload is handed to loadData: for an SSRM workbook the client
    // needs the root uniqueid to key its block requests, not just the sheets.
    const filename = jsondata.filename;
    const activeSheetName = jsondata.actname;
    // ----------------------------------------------------------------
    // 3️⃣ Initialise GridJs, register the server URLs, then feed it the payload
    // ----------------------------------------------------------------
    xs = x_spreadsheet('#gridjs-demo-uid', option);
    // ----------------------------------------------------------------
    // 4️⃣ Register the server URLs the sheet needs before the data arrives
    // ----------------------------------------------------------------
    xs.setImageInfo(imageUrl, imageUploadUrl1, imageUploadUrl2, imageCopyUrl, 1000,"/image/loading.gif");
    xs.setFileDownloadInfo(fileDownloadUrl);
    xs.setOleDownloadInfo(oleDownloadUrl);
    xs.setLazyLoadingUrl(lazyLoadingUrl);
    xs.loadData(jsondata, activeSheetName)
        .updateCellError(function (msg) {
            console.error("Cell update error:", msg);
        });
    // Optional UI tweaks
    if (!jsondata.showtabs) {
        xs.bottombar.hide();               // Hide sheet tabs if not required
    }
    // Store unique identifier and original filename (used by the server)
    xs.setUniqueId(jsondata.uniqueid);
    xs.setFileName(filename);
    // ----------------------------------------------------------------
    // 5️⃣ Set the active cell (fallback to A1 if needed)
    // ----------------------------------------------------------------
   
    if (xs.getActiveSheetName() == activeSheetName)  {
        xs.setActiveCell(jsondata.actrow, jsondata.actcol);
    } else {
        // Fallback – set A1 as active cell
        xs.setActiveCell(0, 0);
    }
    // URL to reopen the demo page
    xs.setOpenFileUrl("/GridJs/Index");
}