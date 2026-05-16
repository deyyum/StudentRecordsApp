using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace StudentRecordsApp
{
    public class Form1 : Form
    {
        private readonly string connectionString =
            "Server=localhost;Port=3306;Database=students_db;Uid=root;Pwd=;";

        // Colors
        private readonly Color BG      = Color.FromArgb(18,  18,  24);
        private readonly Color SURFACE = Color.FromArgb(28,  28,  38);
        private readonly Color CARD    = Color.FromArgb(36,  36,  50);
        private readonly Color ACCENT  = Color.FromArgb(99,  102, 241);
        private readonly Color TEAL    = Color.FromArgb(14,  116, 144);
        private readonly Color DANGER  = Color.FromArgb(239, 68,  68);
        private readonly Color TEXT    = Color.FromArgb(226, 226, 240);
        private readonly Color SUBTEXT = Color.FromArgb(120, 120, 150);
        private readonly Color BORDER  = Color.FromArgb(55,  55,  75);
        private readonly Color MUTED   = Color.FromArgb(50,  50,  68);

        private DataGridView dgvStudents;
        private TextBox txtFirstName, txtLastName, txtAge, txtCourse, txtEmail, txtSearch;
        private Button btnAdd, btnUpdate, btnDelete, btnClear, btnSearch, btnRefresh;
        private Label lblStatus, lblRecordCount;
        private int selectedId = -1;

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }

        public Form1()
        {
            BuildUI();
            LoadStudents();
        }

        private void BuildUI()
        {
            this.Text          = "Student Records System";
            this.Size          = new Size(1100, 720);
            this.MinimumSize   = new Size(1000, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor     = BG;
            this.ForeColor     = TEXT;
            this.Font          = new Font("Segoe UI", 9.5f);

            // ── TOP BAR (title) ───────────────────────────────────────────
            var topBar = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 52,
                BackColor = SURFACE
            };
            var lblTitle = new Label
            {
                Text      = "🎓  Student Records System",
                Font      = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = TEXT,
                Location  = new Point(20, 12),
                AutoSize  = true
            };
            lblStatus = new Label
            {
                Text      = "● Ready",
                Font      = new Font("Segoe UI", 8f),
                ForeColor = SUBTEXT,
                Location  = new Point(20, 34),
                AutoSize  = true
            };
            topBar.Controls.Add(lblStatus);
            topBar.Controls.Add(lblTitle);

            // ── FORM PANEL (input fields + buttons) ───────────────────────
            var formPanel = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 130,
                BackColor = Color.FromArgb(24, 24, 34),
                Padding   = new Padding(20, 12, 20, 10)
            };

            // Row 1 labels
            int row1y = 14, row2y = 75;
            int fw = 175; // field width

            // Row 1: First Name, Last Name, Age, Course, Email
            txtFirstName = FormField(formPanel, "FIRST NAME *", 20,       row1y, fw);
            txtLastName  = FormField(formPanel, "LAST NAME *",  215,      row1y, fw);
            txtAge       = FormField(formPanel, "AGE *",        410,      row1y, 80);
            txtCourse    = FormField(formPanel, "COURSE *",     510,      row1y, fw);
            txtEmail     = FormField(formPanel, "EMAIL",        705,      row1y, fw);

            // Row 2: Buttons
            btnAdd    = ActionBtn("➕ Add",    ACCENT, new Point(20,  row2y), new Size(120, 34));
            btnUpdate = ActionBtn("✏ Update",  TEAL,   new Point(148, row2y), new Size(120, 34));
            btnDelete = ActionBtn("🗑 Delete",  DANGER, new Point(276, row2y), new Size(120, 34));
            btnClear  = ActionBtn("✖ Clear",   MUTED,  new Point(404, row2y), new Size(100, 34));

            btnAdd.Click    += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnClear.Click  += (s, e) => ClearForm();

            formPanel.Controls.AddRange(new Control[]
                { btnAdd, btnUpdate, btnDelete, btnClear });

            // ── SEARCH ROW ────────────────────────────────────────────────
            var searchPanel = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 48,
                BackColor = BG
            };

            lblRecordCount = new Label
            {
                Text      = "— records",
                Font      = new Font("Segoe UI", 8.5f),
                ForeColor = SUBTEXT,
                Location  = new Point(22, 16),
                AutoSize  = true
            };

            txtSearch = new TextBox
            {
                PlaceholderText = "🔍  Search name, course, email...",
                Location        = new Point(160, 12),
                Size            = new Size(280, 26),
                BackColor       = CARD,
                ForeColor       = TEXT,
                BorderStyle     = BorderStyle.FixedSingle,
                Font            = new Font("Segoe UI", 9.5f)
            };
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) SearchStudents(); };

            btnSearch  = SmallBtn("Search", ACCENT, new Point(448, 12), 82);
            btnRefresh = SmallBtn("↺ All",  MUTED,  new Point(538, 12), 68);

            btnSearch.Click  += (s, e) => SearchStudents();
            btnRefresh.Click += (s, e) => { txtSearch.Clear(); LoadStudents(); };

            searchPanel.Controls.AddRange(new Control[]
                { lblRecordCount, txtSearch, btnSearch, btnRefresh });

            // ── GRID ──────────────────────────────────────────────────────
            dgvStudents = new DataGridView
            {
                Dock                      = DockStyle.Fill,
                BackgroundColor           = CARD,
                BorderStyle               = BorderStyle.None,
                AllowUserToAddRows        = false,
                ReadOnly                  = true,
                SelectionMode             = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect               = false,
                AutoSizeColumnsMode       = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible         = false,
                Font                      = new Font("Segoe UI", 9.5f),
                GridColor                 = BORDER,
                CellBorderStyle           = DataGridViewCellBorderStyle.SingleHorizontal,
                EnableHeadersVisualStyles = false
            };
            dgvStudents.RowTemplate.Height = 38;

            dgvStudents.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(22, 22, 32);
            dgvStudents.ColumnHeadersDefaultCellStyle.ForeColor = SUBTEXT;
            dgvStudents.ColumnHeadersDefaultCellStyle.Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            dgvStudents.ColumnHeadersDefaultCellStyle.Padding   = new Padding(12, 0, 0, 0);
            dgvStudents.ColumnHeadersHeight                     = 36;

            dgvStudents.DefaultCellStyle.BackColor              = CARD;
            dgvStudents.DefaultCellStyle.ForeColor              = TEXT;
            dgvStudents.DefaultCellStyle.SelectionBackColor     = Color.FromArgb(70, 72, 170);
            dgvStudents.DefaultCellStyle.SelectionForeColor     = Color.White;
            dgvStudents.DefaultCellStyle.Padding                = new Padding(12, 0, 0, 0);
            dgvStudents.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(30, 30, 44);

            dgvStudents.CellClick += DgvStudents_CellClick;

            // Add in reverse order for DockStyle stacking
            this.Controls.Add(dgvStudents);
            this.Controls.Add(searchPanel);
            this.Controls.Add(formPanel);
            this.Controls.Add(topBar);
        }

        // ── Labeled textbox inside a panel ────────────────────────────────
        private TextBox FormField(Panel parent, string label, int x, int y, int width)
        {
            var lbl = new Label
            {
                Text      = label,
                Font      = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = SUBTEXT,
                Location  = new Point(x, y),
                Size      = new Size(width, 16)
            };
            var box = new TextBox
            {
                Location    = new Point(x, y + 18),
                Size        = new Size(width, 26),
                BackColor   = CARD,
                ForeColor   = TEXT,
                BorderStyle = BorderStyle.FixedSingle,
                Font        = new Font("Segoe UI", 10f)
            };
            parent.Controls.Add(lbl);
            parent.Controls.Add(box);
            return box;
        }

        private Button ActionBtn(string text, Color color, Point loc, Size size)
        {
            var btn = new Button
            {
                Text      = text,
                Location  = loc,
                Size      = size,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Button SmallBtn(string text, Color color, Point loc, int width)
        {
            var btn = new Button
            {
                Text      = text,
                Location  = loc,
                Size      = new Size(width, 26),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        // ══════════════════════════════════════════════════════════════════
        //  DATABASE
        // ══════════════════════════════════════════════════════════════════
        private MySqlConnection GetConnection()
        {
            var con = new MySqlConnection(connectionString);
            con.Open();
            return con;
        }

        private void LoadStudents()
        {
            try
            {
                using (var con = GetConnection())
                {
                    const string sql = @"SELECT id,
                        first_name AS 'First Name', last_name AS 'Last Name',
                        age AS 'Age', course AS 'Course', email AS 'Email'
                        FROM students ORDER BY id DESC";
                    var dt = new DataTable();
                    new MySqlDataAdapter(sql, con).Fill(dt);
                    dgvStudents.DataSource = dt;
                    if (dgvStudents.Columns.Contains("id"))
                        dgvStudents.Columns["id"].Visible = false;
                    lblRecordCount.Text = $"{dt.Rows.Count} record(s) total";
                    SetStatus($"Loaded {dt.Rows.Count} student(s).");
                }
            }
            catch (Exception ex) { ShowError("loading", ex); }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInputs()) return;
            try
            {
                using (var con = GetConnection())
                {
                    var cmd = new MySqlCommand(
                        "INSERT INTO students (first_name,last_name,age,course,email) VALUES (@fn,@ln,@age,@course,@email)", con);
                    BindParams(cmd);
                    cmd.ExecuteNonQuery();
                }
                ShowSuccess("Student added successfully!");
                ClearForm(); LoadStudents();
            }
            catch (Exception ex) { ShowError("adding", ex); }
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedId == -1) { NoSelection(); return; }
            if (!ValidateInputs()) return;
            try
            {
                using (var con = GetConnection())
                {
                    var cmd = new MySqlCommand(
                        "UPDATE students SET first_name=@fn,last_name=@ln,age=@age,course=@course,email=@email WHERE id=@id", con);
                    BindParams(cmd);
                    cmd.Parameters.AddWithValue("@id", selectedId);
                    cmd.ExecuteNonQuery();
                }
                ShowSuccess("Student updated successfully!");
                ClearForm(); LoadStudents();
            }
            catch (Exception ex) { ShowError("updating", ex); }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (selectedId == -1) { NoSelection(); return; }
            if (MessageBox.Show("Delete this student? This cannot be undone.",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                using (var con = GetConnection())
                {
                    var cmd = new MySqlCommand("DELETE FROM students WHERE id=@id", con);
                    cmd.Parameters.AddWithValue("@id", selectedId);
                    cmd.ExecuteNonQuery();
                }
                ShowSuccess("Student deleted.");
                ClearForm(); LoadStudents();
            }
            catch (Exception ex) { ShowError("deleting", ex); }
        }

        private void SearchStudents()
        {
            string kw = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(kw)) { LoadStudents(); return; }
            try
            {
                using (var con = GetConnection())
                {
                    const string sql = @"SELECT id,
                        first_name AS 'First Name', last_name AS 'Last Name',
                        age AS 'Age', course AS 'Course', email AS 'Email'
                        FROM students
                        WHERE first_name LIKE @kw OR last_name LIKE @kw
                           OR course LIKE @kw OR email LIKE @kw
                        ORDER BY id DESC";
                    var cmd = new MySqlCommand(sql, con);
                    cmd.Parameters.AddWithValue("@kw", "%" + kw + "%");
                    var dt = new DataTable();
                    new MySqlDataAdapter(cmd).Fill(dt);
                    dgvStudents.DataSource = dt;
                    if (dgvStudents.Columns.Contains("id"))
                        dgvStudents.Columns["id"].Visible = false;
                    lblRecordCount.Text = $"{dt.Rows.Count} result(s) for \"{kw}\"";
                    SetStatus($"Search: {dt.Rows.Count} result(s).");
                }
            }
            catch (Exception ex) { ShowError("searching", ex); }
        }

        private void DgvStudents_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvStudents.Rows[e.RowIndex];
            selectedId        = Convert.ToInt32(row.Cells["id"].Value);
            txtFirstName.Text = row.Cells["First Name"].Value?.ToString() ?? "";
            txtLastName.Text  = row.Cells["Last Name"].Value?.ToString()  ?? "";
            txtAge.Text       = row.Cells["Age"].Value?.ToString()         ?? "";
            txtCourse.Text    = row.Cells["Course"].Value?.ToString()      ?? "";
            txtEmail.Text     = row.Cells["Email"].Value?.ToString()       ?? "";
            SetStatus($"Selected: {txtFirstName.Text} {txtLastName.Text}  (ID {selectedId})");
        }

        private void BindParams(MySqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@fn",     txtFirstName.Text.Trim());
            cmd.Parameters.AddWithValue("@ln",     txtLastName.Text.Trim());
            cmd.Parameters.AddWithValue("@age",    int.Parse(txtAge.Text.Trim()));
            cmd.Parameters.AddWithValue("@course", txtCourse.Text.Trim());
            cmd.Parameters.AddWithValue("@email",  txtEmail.Text.Trim());
        }

        private void ClearForm()
        {
            txtFirstName.Text = txtLastName.Text =
            txtAge.Text = txtCourse.Text = txtEmail.Text = "";
            selectedId = -1;
            SetStatus("Form cleared. Ready for new entry.");
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(txtFirstName.Text) ||
                string.IsNullOrWhiteSpace(txtLastName.Text)  ||
                string.IsNullOrWhiteSpace(txtAge.Text)       ||
                string.IsNullOrWhiteSpace(txtCourse.Text))
            {
                MessageBox.Show("Please fill in all required fields (*).",
                    "Missing Fields", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (!int.TryParse(txtAge.Text, out int age) || age < 1 || age > 120)
            {
                MessageBox.Show("Age must be a valid number (1–120).",
                    "Invalid Age", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void NoSelection() =>
            MessageBox.Show("Click a row in the table first to select a student.",
                "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void SetStatus(string msg) => lblStatus.Text = "●  " + msg;

        private void ShowSuccess(string msg) =>
            MessageBox.Show(msg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void ShowError(string action, Exception ex) =>
            MessageBox.Show($"Error while {action}:\n\n{ex.Message}",
                "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
