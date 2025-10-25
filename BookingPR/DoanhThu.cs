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
    public partial class DoanhThu : Form
    {
        private RadioButton rbDay;
        private RadioButton rbMonth;
        private DateTimePicker dtPicker;
        private Button btnRun;

        public DoanhThu()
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

            // ensure reportViewer1 is below toolbar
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
                var rdlcPath = Path.Combine(Application.StartupPath, "Reports", "DoanhThu.rdlc");
                reportViewer1.Reset();
                reportViewer1.ProcessingMode = ProcessingMode.Local;
                reportViewer1.LocalReport.ReportPath = rdlcPath;
                reportViewer1.LocalReport.DataSources.Clear();

                using (var db = new Model1())
                {
                    if (rbDay.Checked)
                    {
                        var date = dtPicker.Value.Date;
                        var orders = await db.DatBan
                            .Where(d => DbFunctions.TruncateTime(d.GioDat) == date)
                            .Select(d => new
                            {
                                DatBanID = d.DatBanID,
                                KhachHang = d.KhachHang.HoTen,
                                GioDat = d.GioDat,
                                // Sum nội bộ trả về decimal? -> fallback 0m
                                TongTien = d.ChiTietDatBan.Sum(ct => (decimal?)ct.SoLuong * ct.MonAn.Gia) ?? 0m
                            })
                            .OrderByDescending(x => x.GioDat)
                            .ToListAsync();

                        var ds = new ReportDataSource("OrdersDataset", orders);
                        reportViewer1.LocalReport.DataSources.Add(ds);
                        reportViewer1.LocalReport.SetParameters(new ReportParameter[] {
                            new ReportParameter("ReportPeriod", $"Ngày: {date:d}")
                        });
                    }
                    else // month — rewritten to avoid nested Sum/?? translation issues
                    {
                        int month = dtPicker.Value.Month;
                        int year = dtPicker.Value.Year;

                        // Lấy từng chi tiết (amount) gán ngày => nhóm theo ngày => tổng doanh thu
                        var daily = await db.DatBan
                            .Where(d => d.GioDat.Month == month && d.GioDat.Year == year)
                            .SelectMany(d => d.ChiTietDatBan.Select(ct => new
                            {
                                Date = DbFunctions.TruncateTime(d.GioDat),
                                Amount = (decimal?)ct.SoLuong * ct.MonAn.Gia
                            }))
                            .GroupBy(x => x.Date)
                            .Select(g => new
                            {
                                Ngay = g.Key.HasValue ? g.Key.Value.ToString("d") : string.Empty,
                                DoanhThu = g.Sum(x => x.Amount) ?? 0m
                            })
                            .OrderBy(x => x.Ngay)
                            .ToListAsync();

                        var ds = new ReportDataSource("DailyRevenueDataset", daily);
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

        private void DoanhThu_Load(object sender, EventArgs e)
        {
            // nothing automatic; user clicks "Chạy báo cáo"
        }
    }
}