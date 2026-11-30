# WaterNetworkMonitoring

WaterNetworkMonitoring is a Windows application for clean water and wastewater in Blagoevgrad. The detailed part is Zapad. It shows buildings, proposed pipes, loggers and readings on the map.

The readings and rain dates are created for this prototype. The pipes are proposed connections, not the real underground pipe plans.

## What is needed

- A Windows computer.
- Visual Studio with the .NET desktop development tools.
- The .NET 8 SDK.
- SQL Server installed and running.
- Internet access to restore the NuGet packages and load OpenStreetMap tiles.

## Open the project and create the database

1. Open `WaterNetworkMonitoring.sln` in Visual Studio.
2. Right-click the solution and select **Restore NuGet Packages**. Wait until it finishes.
3. Set **WaterNetworkMonitoring** as the startup project.
4. Open `WaterNetworkMonitoring/Data/AppDbContext.cs`. Replace `DenislavPC\MSSQLSERVER01` with your own SQL Server name. Keep `WaterNetworkDB` as the database name. The connection uses Windows Authentication, so your Windows account needs permission to create and use this database.
5. Stop the application if it is running. Open **Tools > NuGet Package Manager > Package Manager Console**. Select **WaterNetworkMonitoring** as the default project and run:

   ```powershell
   EntityFrameworkCore\Update-Database
   ```

This creates the database and adds the saved devices, readings and repair data. The readings cover September, October and November 2026. The migrations are already included, so `Add-Migration` is not needed for the first setup.

## Create the first Admin account

The database does not create an account automatically. The first Admin account needs to be added once.

1. Open `WaterNetworkMonitoring/Program.cs` and temporarily change:

   ```csharp
   Application.Run(new LoginForm());
   ```

   to:

   ```csharp
   Application.Run(new RegisterForm());
   ```

2. Run the application. Enter a username, email and password, confirm the password, select **Admin** and save the account.
3. After the application closes, change the line back to `Application.Run(new LoginForm());` and save the file.
4. Run the application again and log in with the account you created.

The Admin can create other accounts from **Account Management**.

## What the application shows

- **Dashboard** shows Zapad, the water balance, graphs and a possible clean-water leak.
- **Loggers** shows all city zones. The saved clean-water readings are only for Zapad.
- **Water Meters** shows the 67 Zapad meters and their monthly water use in litres.
- **Waste Water** shows the proposed wastewater network, its three loggers and a possible blockage.
- **Account Management** is available only to Admin accounts.

For clean water, the application compares supplied water with the water used by the meters. CUSUM checks if the difference becomes unusual. Pressure gives extra information. September and November have normal clean-water data. October includes the possible leak at the Skaptopara branch and the later repair.

For wastewater, the application compares flow and water level with normal readings from the same time of day. It leaves rainy readings out of the blockage check. September is normal. The problem at W2 starts in October and becomes stronger in November.

## Run the tests

Open **Test > Test Explorer** in Visual Studio and select **Run All Tests**. There are 19 NUnit tests for the calculations, missing readings, time values and example data. These tests do not need a running SQL Server database.
