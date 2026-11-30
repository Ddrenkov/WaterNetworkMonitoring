using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WaterNetworkMonitoring.Models;

namespace WaterNetworkMonitoring
{
    public partial class MainForm : Form
    {
        private readonly Account currentAccount;

        public MainForm(Account account)
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
            panelContent.Resize += panelContent_Resize;

            currentAccount = account;

            SetupUserAccess();
            btnDashboard_Click(this, EventArgs.Empty);
        }

        private void SetupUserAccess()
        {
            btnAccountManagement.Visible =
                currentAccount.Role == "Admin";
        }
       
        // Opens the accounts page for the current Admin account.
        private void btnAccountManagement_Click(object sender, EventArgs e)
        {
            if (currentAccount.Role != "Admin")
            {
                return;
            }

            foreach (Control content in panelContent.Controls.Cast<Control>().ToArray())
            {
                content.Dispose();
            }

            var accounts = new AccountManagementForm(currentAccount)
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            accounts.CurrentAccountChanged += (_, _) =>
            {
                SetupUserAccess();
                if (currentAccount.Role != "Admin") btnDashboard_Click(this, EventArgs.Empty);
            };
            panelContent.Controls.Add(accounts);
            accounts.Show();
        }
        private void panelContent_Resize(object? sender, EventArgs e)
        {
            CenterContent();
        }

        private void CenterContent()
        {
            foreach (Control content in panelContent.Controls)
            {
                if (content.Dock != DockStyle.None)
                {
                    continue;
                }

                content.Location = new Point(
                    Math.Max(0, (panelContent.ClientSize.Width - content.Width) / 2),
                    Math.Max(0, (panelContent.ClientSize.Height - content.Height) / 2));
            }
        }
        private void btnLogout_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        // Replaces the old page with the dashboard, which loads its map and readings.
        private void btnDashboard_Click(object sender, EventArgs e)
        {
            foreach (Control content in panelContent.Controls.Cast<Control>().ToArray())
            {
                content.Dispose();
            }

            DashboardControl dashboard = new DashboardControl
            {
                Dock = DockStyle.Fill
            };

            panelContent.Controls.Add(dashboard);
        }

        // Opens the Loggers page, which loads the zones and logger data.
        private void btnLoggers_Click(object sender, EventArgs e)
        {
            foreach (Control content in panelContent.Controls.Cast<Control>().ToArray())
            {
                content.Dispose();
            }

            var loggers = new Loggers
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            panelContent.Controls.Add(loggers);
            loggers.Show();
        }
        // Opens the Water Meters page, which loads buildings and monthly water use.
        private void btnWaterMeters_Click(object sender, EventArgs e)
        {
            foreach (Control content in panelContent.Controls.Cast<Control>().ToArray())
            {
                content.Dispose();
            }

            var waterMeters = new WaterMeters
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            panelContent.Controls.Add(waterMeters);
            waterMeters.Show();
        }

        // Opens the Waste Water page, which loads the pipe network and logger readings.
        private void btnWasteWater_Click(object sender, EventArgs e)
        {
            foreach (Control content in panelContent.Controls.Cast<Control>().ToArray()) content.Dispose();
            var wasteWater = new WasteWater
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            panelContent.Controls.Add(wasteWater);
            wasteWater.Show();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }
    }
}




