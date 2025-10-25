using BookingPR.Data;
using Microsoft.Reporting.WinForms;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BookingPR
{
    public partial class SoLuongMon : Form
    {
        private RadioButton rbDay;
        private RadioButton rbMonth;
        private DateTimePicker dtPicker;
        private Button btnRun;

        public SoLuongMon()
        {
            InitializeComponent();
            InitializeToolbar();
        }

        private void InitializeToolbar()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 36 };
            rbDay = new RadioButton { Text = "Theo ngày", Left = 8, Top = 8, Checked = true };
            rbMonth = new RadioButton { Text = "Theo tháng", Left = 110, Top = 8 };
            dtPicker = new DateTimePicker { Left = 210, Top = 6, Width = 140, Format = DateTimePickerFormat.Short };
            btnRun = new Button { Text = "Chạy báo cáo", Left = 370, Top = 4, Width = 120 };
            btnRun.Click += async (s, e) => await RunReportAsync();

            panel.Controls.Add(rbDay);
            panel.Controls.Add(rbMonth);
            panel.Controls.Add(dtPicker);
            panel.Controls.Add(btnRun);

            // đặt reportViewer1 nằm dưới toolbar (reportViewer1 được tạo trong Designer)
            if (this.Controls.Contains(reportViewer1))
            {
                reportViewer1.Dock = DockStyle.Fill;
                this.Controls.Add(panel);
                this.Controls.SetChildIndex(panel, 0);
            }
            else
            {
                this.Controls.Add(panel);
            }
        }

        private async Task RunReportAsync()
        {
            btnRun.Enabled = false;
            try
            {
                var rdlcPath = Path.Combine(Application.StartupPath, "Reports", "SoLuongMon.rdlc");
                reportViewer1.Reset();
                reportViewer1.ProcessingMode = ProcessingMode.Local;
                reportViewer1.LocalReport.ReportPath = rdlcPath;
                reportViewer1.LocalReport.DataSources.Clear();

                using (var db = new Model1())
                {
                    if (rbDay.Checked)
                    {
                        var date = dtPicker.Value.Date;
                        var list = await db.DatBan
                            .Where(d => DbFunctions.TruncateTime(d.GioDat) == date)
                            .SelectMany(d => d.ChiTietDatBan.Select(ct => new
                            {
                                TenMon = ct.MonAn.TenMon,
                                SoLuong = (int?)ct.SoLuong
                            }))
                            .GroupBy(x => x.TenMon)
                            .Select(g => new
                            {
                                TenMon = g.Key,
                                SoLuong = g.Sum(x => x.SoLuong) ?? 0
                            })
                            .OrderByDescending(x => x.SoLuong)
                            .ToListAsync();

                        var ds = new ReportDataSource("DishQuantityDataset", list);
                        reportViewer1.LocalReport.DataSources.Add(ds);
                        reportViewer1.LocalReport.SetParameters(new ReportParameter[] {
                            new ReportParameter("ReportPeriod", $"Ngày: {date:d}")
                        });
                    }
                    else // month
                    {
                        int month = dtPicker.Value.Month;
                        int year = dtPicker.Value.Year;
                        var list = await db.DatBan
                            .Where(d => d.GioDat.Month == month && d.GioDat.Year == year)
                            .SelectMany(d => d.ChiTietDatBan.Select(ct => new
                            {
                                TenMon = ct.MonAn.TenMon,
                                SoLuong = (int?)ct.SoLuong
                            }))
                            .GroupBy(x => x.TenMon)
                            .Select(g => new
                            {
                                TenMon = g.Key,
                                SoLuong = g.Sum(x => x.SoLuong) ?? 0
                            })
                            .OrderByDescending(x => x.SoLuong)
                            .ToListAsync();

                        var ds = new ReportDataSource("DishQuantityDataset", list);
                        reportViewer1.LocalReport.DataSources.Add(ds);
                        reportViewer1.LocalReport.SetParameters(new ReportParameter[] {
                            new ReportParameter("ReportPeriod", $"Tháng: {month}/{year}")
                        });
                    }

                    reportViewer1.RefreshReport();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi tạo báo cáo: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnRun.Enabled = true;
            }
        }

        private void SoLuongMon_Load(object sender, EventArgs e)
        {
            // chờ người dùng nhấn "Chạy báo cáo"
        }
    }
}
