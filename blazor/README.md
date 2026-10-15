# Outdoor Excellence Sales Management (Blazor)

A sales management demo for a fictional outdoor-equipment wholesaler, built with Blazor WebAssembly and Syncfusion Blazor components. It runs entirely in the browser on JSON demo data: there is no server, database or sign-in.

Five pages:

- **Dashboard**: four KPI cards and three charts (monthly sales, sales by category, units by location) for the Sales Manager, a Team Lead or a Sales Rep. Each chart can switch to a data table.
- **Orders**: a product catalog to build and place an order, an order pipeline board (drag cards between statuses, or use their buttons) and the order history with expandable lines.
- **Appointments**: the Sales Manager's calendar, with add, edit, delete and recurring appointments.
- **Team**: the sales organisation in a grid with add, edit, delete, search and Excel/PDF export.
- **Organisation**: the reporting structure as a chart that follows Team edits.

An **AI Assist** button at the bottom right of every page opens a panel that answers questions about the sales data. The answers are computed from the demo data by `Ai/SampleInsightsProvider.cs`; no AI model is called.

## Requirements

- .NET SDK 10 (`dotnet --version` shows 10.0.100 or later; `global.json` allows newer feature bands).
- A Syncfusion license key for version 34.x. Without one the app runs with a trial notice.

## Set up the license key

Copy the example file and put your key in it:

```sh
cp src/SalesManagement/wwwroot/appsettings.Development.example.json src/SalesManagement/wwwroot/appsettings.Development.json
```

```json
{ "SyncfusionLicenseKey": "your-syncfusion-license-key" }
```

`appsettings.Development.json` is ignored by git, and `Program.cs` registers the key at startup. It is read only when the app runs in the Development environment, which is what `dotnet run` uses.

A WebAssembly app's files are downloaded by the browser, so anyone who opens a deployed copy can read a key placed in its settings. Before you deploy a published copy, decide how your organisation delivers the key, for example from your own server at startup.

## Run

```sh
cd frontend/blazor
dotnet run --project src/SalesManagement
```

Open the address it prints (http://localhost:5180 by default). The first load downloads the .NET runtime and takes a few seconds; later loads come from the browser cache.

## Test

```sh
dotnet test
```

The tests in `tests/SalesManagement.Tests` cover the business rules: fixture validation, date rebasing, dashboard numbers, order creation and status moves, the board order, appointments, team edits, the saved changes and the sample answers.

## Publish

```sh
dotnet publish src/SalesManagement -c Release -o publish
```

`publish/wwwroot` is a static site that any web server can host. Serve it with a fallback to `index.html` so that page addresses such as `/orders` load the app. A published copy runs in the Production environment and does not read `appsettings.Development.json`; see the license-key section above.

## Data

The demo data is in `src/SalesManagement/wwwroot/data/*.json` (orders, order items, products, categories, clients, outlets, employees, job titles, appointments), with `manifest.json` naming the dataset version. Product and profile pictures are in `wwwroot/images/`. When the app loads, every date is moved by whole weeks so the data's reference date (2026-10-06) lands near today, so the dashboard always shows current months.

## Where changes are kept

Every edit (orders, status moves, appointments, team changes) stays in the browser. By default edits are kept per browser tab in `sessionStorage`, and **Reset demo data** returns to the original data. To keep edits across tabs and browser restarts, set `"Persistence": "browser"` in `wwwroot/appsettings.json`; edits then go to `localStorage`, and edits saved for an older dataset version (`manifest.json`) are removed at startup.

## What is simulated

- No back end: data comes from the JSON files and changes stay in the browser.
- The visitor acts as the Sales Manager, Bob Jones; the dashboard's role pickers only change what the dashboard shows.
- AI Assist answers are sample answers computed from the data, labelled as such in the panel.

## Project layout

| Folder | Contents |
| --- | --- |
| `src/SalesManagement/Domain` | Business types and rules: fixtures, rebasing, selectors, commands, board order |
| `src/SalesManagement/State` | The sales store, saved changes, view state, theme, browser storage |
| `src/SalesManagement/Shell`, `Layout`, `Shared` | Navigation, top bar, shared components and formats |
| `src/SalesManagement/Pages` | The five pages |
| `src/SalesManagement/Assistant`, `Ai` | The AI Assist button, panel and sample answers |
| `src/SalesManagement/wwwroot` | Page host, styles and design tokens, scripts, data and images |
| `tests/SalesManagement.Tests` | xUnit tests |

## Syncfusion components

Chart, Accumulation Chart, Dashboard Layout, Card, DropDownList, ComboBox, ListView, TextBox, NumericTextBox, Button, Toast, Schedule, Grid, Kanban, Diagram, AI AssistView, Sidebar, Tab, Tooltip and Floating Action Button, from the `Syncfusion.Blazor.*` 34.2.8 packages with the Tailwind 3 light and dark themes.
