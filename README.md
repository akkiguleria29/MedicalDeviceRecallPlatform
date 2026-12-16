# ANDtr Medical Device Safety and Recall Notice Platform

ASP.NET Core MVC (.NET 8) web application with an SQLite database (Entity Framework Core).

## Run
1. Open `MedicalDeviceRecallPlatform.csproj` in Visual Studio 2022.
2. Press F5. The database (`recallplatform.db`) is created and seeded automatically on first run.
3. The provided FDA dataset (FDAdataset.xlsx) was converted to `wwwroot/data/FDAdataset.csv` and is imported on first run. To re-import, delete `recallplatform.db`.

## Demo accounts
| Role | Email | Password |
|---|---|---|
| Employee | employee@andtr.com | Employee123! |
| Customer | customer@cityhospital.org | Customer123! |

## Features
- Login with two roles (Employee, Customer)
- Search notices by keywords, type, risk level, manufacturer and date, with relevance ranking
- Create, edit and delete risk reviews
- Add notices to a review with a relevance rating and findings
- Comment threads for employees and customers
- Share reviews with selected customers
- Printable review report
