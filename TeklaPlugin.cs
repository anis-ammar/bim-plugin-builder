using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Tekla.Structures.Plugins;
using Tekla.Structures.Dialog;
using Tekla.Structures.Model;
using Tekla.Structures.Model.UI;

namespace MonPlugin
{
    public class StructuresData
    {
        [StructuresField("dummy")]
        public int Dummy;
    }

    public class MonPluginForm : PluginFormBase
    {
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private static readonly IntPtr HWND_TOPMOST   = new IntPtr(-1);
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;

        private DataGridView grid;
        private Button btnLister;
        private Button btnExporter;
        private Label lblStatus;

        private List<Tekla.Structures.Identifier> _identifiers
            = new List<Tekla.Structures.Identifier>();

        // Bloque l'evenement CellValueChanged pendant le chargement
        private bool _loading = false;

        public MonPluginForm()
        {
            this.Text = "MonPlugin - Gestionnaire de poutres";
            this.Size = new System.Drawing.Size(500, 520);
            this.StartPosition = FormStartPosition.CenterScreen;

            this.Activated  += (s, e) => SetWindowPos(this.Handle, HWND_TOPMOST,   0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
            this.Deactivate += (s, e) => SetWindowPos(this.Handle, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);

            // --- DataGridView ---
            grid = new DataGridView();
            grid.Location = new System.Drawing.Point(10, 10);
            grid.Size = new System.Drawing.Size(465, 370);
            grid.ReadOnly = false;          // edition activee
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = System.Drawing.Color.White;

            // Colonne N° : non editable
            var colNum = new DataGridViewTextBoxColumn();
            colNum.Name = "num"; colNum.HeaderText = "N°"; colNum.Width = 35;
            colNum.ReadOnly = true;

            // Colonnes editables
            var colNom = new DataGridViewTextBoxColumn();
            colNom.Name = "nom"; colNom.HeaderText = "Nom"; colNom.Width = 90;

            var colProfil = new DataGridViewTextBoxColumn();
            colProfil.Name = "profil"; colProfil.HeaderText = "Profil"; colProfil.Width = 90;

            var colMat = new DataGridViewTextBoxColumn();
            colMat.Name = "materiau"; colMat.HeaderText = "Materiau"; colMat.Width = 90;

            // Colonne Longueur : editable (recalcule le EndPoint)
            var colLong = new DataGridViewTextBoxColumn();
            colLong.Name = "longueur"; colLong.HeaderText = "Longueur (mm)"; colLong.Width = 110;
            colLong.DefaultCellStyle.BackColor = System.Drawing.Color.LightYellow;

            grid.Columns.AddRange(colNum, colNom, colProfil, colMat, colLong);

            grid.SelectionChanged  += OnSelectionChanged;
            grid.CellValueChanged  += OnCellValueChanged;
            // Valide la cellule quand on quitte (Enter ou Tab)
            grid.CurrentCellDirtyStateChanged += (s, e) => {
                if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            // Colorer les colonnes editables en jaune pale
            grid.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.LightGray;
            colNom.DefaultCellStyle.BackColor     = System.Drawing.Color.LightYellow;
            colProfil.DefaultCellStyle.BackColor  = System.Drawing.Color.LightYellow;
            colMat.DefaultCellStyle.BackColor     = System.Drawing.Color.LightYellow;

            // --- Boutons ---
            btnLister = new Button();
            btnLister.Text = "Lister les poutres";
            btnLister.Location = new System.Drawing.Point(10, 395);
            btnLister.Size = new System.Drawing.Size(150, 30);
            btnLister.Click += OnLister;

            btnExporter = new Button();
            btnExporter.Text = "Exporter CSV";
            btnExporter.Location = new System.Drawing.Point(175, 395);
            btnExporter.Size = new System.Drawing.Size(150, 30);
            btnExporter.Click += OnExporter;

            lblStatus = new Label();
            lblStatus.Location = new System.Drawing.Point(10, 440);
            lblStatus.Size = new System.Drawing.Size(465, 20);
            lblStatus.ForeColor = System.Drawing.Color.Green;

            this.Controls.Add(grid);
            this.Controls.Add(btnLister);
            this.Controls.Add(btnExporter);
            this.Controls.Add(lblStatus);
        }

        // ── Lister ──────────────────────────────────────────────────────────
        private void OnLister(object sender, EventArgs e)
        {
            _loading = true;
            grid.Rows.Clear();
            _identifiers.Clear();

            Model model = new Model();
            if (!model.GetConnectionStatus())
            {
                MessageBox.Show("Pas connecté au modèle Tekla !", "Erreur");
                _loading = false;
                return;
            }

            ModelObjectEnumerator objects = model.GetModelObjectSelector().GetAllObjects();
            int count = 0;

            while (objects.MoveNext())
            {
                if (objects.Current is Beam)
                {
                    Beam beam = (Beam)objects.Current;
                    count++;

                    double length = 0;
                    beam.GetReportProperty("LENGTH", ref length);
                    string longueur = Math.Round(length).ToString() + " mm";

                    grid.Rows.Add(count, beam.Name, beam.Profile.ProfileString,
                                  beam.Material.MaterialString, longueur);
                    _identifiers.Add(beam.Identifier);
                }
            }

            _loading = false;
            lblStatus.Text = count + " poutre(s) trouvée(s).";
        }

        // ── Modification d'une cellule → mise a jour Tekla ──────────────────
        private void OnCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_loading) return;
            if (e.RowIndex < 0 || e.RowIndex >= _identifiers.Count) return;

            string colName = grid.Columns[e.ColumnIndex].Name;

            // Seules nom, profil, materiau, longueur sont modifiables
            if (colName != "nom" && colName != "profil" && colName != "materiau" && colName != "longueur") return;

            object cellVal = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            string newValue = cellVal != null ? cellVal.ToString() : "";

            Model model = new Model();
            if (!model.GetConnectionStatus()) return;

            Beam beam = model.SelectModelObject(_identifiers[e.RowIndex]) as Beam;
            if (beam == null) return;

            bool changed = false;

            if (colName == "nom")
            {
                beam.Name = newValue;
                changed = true;
            }
            else if (colName == "profil")
            {
                beam.Profile.ProfileString = newValue;
                changed = true;
            }
            else if (colName == "materiau")
            {
                beam.Material.MaterialString = newValue;
                changed = true;
            }
            else if (colName == "longueur")
            {
                // Nettoyer la valeur : supprimer " mm" si present
                string cleaned = newValue.Replace("mm", "").Trim();
                double newLength;

                if (!double.TryParse(cleaned, out newLength) || newLength <= 0)
                {
                    lblStatus.Text = "⚠ Longueur invalide : entrez une valeur en mm (ex: 6000)";
                    lblStatus.ForeColor = System.Drawing.Color.Red;
                    return;
                }

                // Calculer la direction de la poutre (vecteur unitaire Start → End)
                Tekla.Structures.Geometry3d.Point start = beam.StartPoint;
                Tekla.Structures.Geometry3d.Point end   = beam.EndPoint;

                double dx = end.X - start.X;
                double dy = end.Y - start.Y;
                double dz = end.Z - start.Z;
                double currentLength = Math.Sqrt(dx*dx + dy*dy + dz*dz);

                if (currentLength == 0) return;

                // Vecteur unitaire * nouvelle longueur
                double ratio = newLength / currentLength;
                beam.EndPoint = new Tekla.Structures.Geometry3d.Point(
                    start.X + dx * ratio,
                    start.Y + dy * ratio,
                    start.Z + dz * ratio
                );

                changed = true;
            }

            if (changed)
            {
                bool ok = beam.Modify();
                model.CommitChanges();

                // Rafraichir la longueur affichee apres toute modification
                double updatedLength = 0;
                beam.GetReportProperty("LENGTH", ref updatedLength);
                _loading = true;
                grid.Rows[e.RowIndex].Cells["longueur"].Value = Math.Round(updatedLength).ToString() + " mm";
                _loading = false;

                if (ok)
                    lblStatus.Text = "✔ Modifié : ligne " + (e.RowIndex + 1) + " → " + colName + " = " + newValue;
                else
                    lblStatus.Text = "⚠ Echec modification ligne " + (e.RowIndex + 1);

                lblStatus.ForeColor = ok ? System.Drawing.Color.Green : System.Drawing.Color.Red;
            }
        }

        // ── Selection dans Tekla au clic ─────────────────────────────────────
        private void OnSelectionChanged(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) return;

            int rowIndex = grid.SelectedRows[0].Index;
            if (rowIndex < 0 || rowIndex >= _identifiers.Count) return;

            Model model = new Model();
            if (!model.GetConnectionStatus()) return;

            Beam beam = model.SelectModelObject(_identifiers[rowIndex]) as Beam;
            if (beam == null) return;

            Tekla.Structures.Model.UI.ModelObjectSelector selector =
                new Tekla.Structures.Model.UI.ModelObjectSelector();
            selector.Select(new System.Collections.ArrayList(new List<ModelObject> { beam }));

            this.BeginInvoke(new Action(() => { this.Activate(); this.Focus(); }));
        }

        // ── Export CSV ───────────────────────────────────────────────────────
        private void OnExporter(object sender, EventArgs e)
        {
            if (grid.Rows.Count == 0)
            {
                MessageBox.Show("Aucune donnée à exporter. Cliquez d'abord sur 'Lister les poutres'.", "Info");
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "CSV files (*.csv)|*.csv";
            dlg.FileName = "poutres.csv";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("N°;Nom;Profil;Materiau;Longueur");

                foreach (DataGridViewRow row in grid.Rows)
                {
                    sb.AppendLine(
                        row.Cells["num"].Value + ";" +
                        row.Cells["nom"].Value + ";" +
                        row.Cells["profil"].Value + ";" +
                        row.Cells["materiau"].Value + ";" +
                        row.Cells["longueur"].Value
                    );
                }

                System.IO.File.WriteAllText(dlg.FileName, sb.ToString(),
                    System.Text.Encoding.UTF8);

                MessageBox.Show("Export réussi !\n" + dlg.FileName, "Succès");
            }
        }
    }

    [Plugin("MonPlugin")]
    [PluginUserInterface("MonPlugin.MonPluginForm")]
    public class MonPlugin : PluginBase
    {
        private StructuresData _data;

        public MonPlugin(StructuresData data) { _data = data; }

        public override List<InputDefinition> DefineInput()
        {
            return new List<InputDefinition>();
        }

        public override bool Run(List<InputDefinition> input)
        {
            return true;
        }
    }
}
