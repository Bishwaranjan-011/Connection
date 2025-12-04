using System;
using System.Data;
using static Microsoft.VisualBasic.Interaction;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;


namespace Connection
{
    public partial class EmployeeDateTable : Form
    {
        string imgPath = "";
        byte[] imgData = null;
        SqlConnection con;
        SqlCommand cmd;
        SqlDataReader dr;
        public EmployeeDateTable()
        {
            InitializeComponent();
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void btnSelect_Click(object sender, EventArgs e)
        {
            string Value = InputBox("Enter Employee No. to Search.");
            if (int.TryParse(Value, out int Eno))
            {
                try
                {
                    cmd.CommandText = "Employee_Select";
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@Eno", Eno);
                    cmd.Parameters.AddWithValue("@Status", true);

                    con.Open();
                    dr = cmd.ExecuteReader();
                    if (dr.Read())
                    {
                        textBox1.Text = dr["Eno"].ToString();
                        textBox2.Text = dr["Ename"].ToString();
                        textBox3.Text = dr["Job"].ToString();
                        textBox4.Text = dr["Salary"].ToString();

                        if (dr["Photo"] != DBNull.Value)
                        {
                            imgData = (byte[])dr["Photo"];
                            using (MemoryStream ms = new MemoryStream(imgData))
                            {
                                pictureBox1.Image = Image.FromStream(ms);
                            }
                            imgPath = ""; // since image came from DB, path is empty
                        }
                        else
                        {
                            imgData = null;
                            imgPath = "";
                            pictureBox1.Image = null;
                        }
                    }
                    else
                    {
                        MessageBox.Show("No employee exists with the given number.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error Message", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (dr != null && !dr.IsClosed) dr.Close();
                    con.Close();
                }
            }
            else
            {
                MessageBox.Show("Employee No. should be integer value.", "Conversion Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        

        private void EmployeeDateTable_Load(object sender, EventArgs e)
        {
            string ConStr = ConfigurationManager.ConnectionStrings["SqlConStr"].ConnectionString;
            con = new SqlConnection(ConStr);
            cmd = new SqlCommand();
            cmd.Connection = con;
            cmd.CommandType = CommandType.StoredProcedure;

            // UI initial state
            btnNew.Text = "New";
            textBox1.ReadOnly = true;
            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            imgPath = "";
            imgData = null;
            pictureBox1.Image = null;
            textBox1.Text = textBox2.Text = textBox3.Text = textBox4.Text = "";
            textBox2.Focus();
            btnNew.Text = "New";
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            if (btnNew.Text == "New")
            {
                btnClear.PerformClick();
                btnNew.Text = "Insert";
                textBox2.Focus();
            }
            else // Insert
            {
                try
                {
                    cmd.CommandText = "Employee_Insert";
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@Ename", textBox2.Text.Trim());
                    cmd.Parameters.AddWithValue("@Job", textBox3.Text.Trim());

                    // parse salary safely
                    if (decimal.TryParse(textBox4.Text.Trim(), out decimal sal))
                        cmd.Parameters.AddWithValue("@Salary", sal);
                    else
                        cmd.Parameters.AddWithValue("@Salary", DBNull.Value);

                    if (!string.IsNullOrWhiteSpace(imgPath))
                    {
                        imgData = File.ReadAllBytes(imgPath);
                        cmd.Parameters.AddWithValue("@Photo", imgData);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@Photo", DBNull.Value);
                        cmd.Parameters["@Photo"].SqlDbType = SqlDbType.VarBinary;
                    }

                    // output parameter for new Eno
                    cmd.Parameters.Add("@Eno", SqlDbType.Int).Direction = ParameterDirection.Output;

                    con.Open();
                    cmd.ExecuteNonQuery();

                    textBox1.Text = cmd.Parameters["@Eno"].Value.ToString();

                    // reset image tracking after insert
                    imgData = null;
                    imgPath = "";
                    MessageBox.Show("Record inserted successfully.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error Message", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    con.Close();
                    btnNew.Text = "New";
                }
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("Please select an employee first.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                cmd.CommandText = "Employee_Update";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@Eno", int.Parse(textBox1.Text.Trim()));
                cmd.Parameters.AddWithValue("@Ename", textBox2.Text.Trim());
                cmd.Parameters.AddWithValue("@Job", textBox3.Text.Trim());

                if (decimal.TryParse(textBox4.Text.Trim(), out decimal sal))
                    cmd.Parameters.AddWithValue("@Salary", sal);
                else
                    cmd.Parameters.AddWithValue("@Salary", DBNull.Value);

                // Photo logic: three cases handled
                if (imgData == null && string.IsNullOrWhiteSpace(imgPath))
                {
                    // no image provided (null)
                    cmd.Parameters.AddWithValue("@Photo", DBNull.Value);
                    cmd.Parameters["@Photo"].SqlDbType = SqlDbType.VarBinary;
                }
                else if (!string.IsNullOrWhiteSpace(imgPath))
                {
                    // a new image file chosen by user
                    imgData = File.ReadAllBytes(imgPath);
                    cmd.Parameters.AddWithValue("@Photo", imgData);
                }
                else if (string.IsNullOrWhiteSpace(imgPath) && imgData != null)
                {
                    // image bytes already present (from DB) and user didn't change it
                    cmd.Parameters.AddWithValue("@Photo", imgData);
                }

                con.Open();
                cmd.ExecuteNonQuery();
                MessageBox.Show("Record updated in Database-Table.", "Information Message", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                con.Close();
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("Please select an employee first.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                cmd.CommandText = "Employee_Delete";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@Eno", int.Parse(textBox1.Text.Trim()));

                con.Open();
                cmd.ExecuteNonQuery();

                btnClear.PerformClick();
                MessageBox.Show("Record deleted from Database-Table.", "Information Message", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                con.Close();
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            if (con != null && con.State != ConnectionState.Closed)
                con.Close();

            this.Close();
        }

        private void btnLoadImage_Click(object sender, EventArgs e)
        {
            openFileDialog1.Filter = "Jpeg Images|*.jpg|Bitmap Images|*.bmp|PNG Images|*.png|All Files|*.*";
            DialogResult result = openFileDialog1.ShowDialog();
            if (result == DialogResult.OK)
            {
                imgPath = openFileDialog1.FileName;
                pictureBox1.ImageLocation = imgPath;
                // imgData remains null until insert/update where File.ReadAllBytes is called
            }
        }

        private void btnClearImage_Click(object sender, EventArgs e)
        {
            imgPath = "";
            imgData = null;
            pictureBox1.Image = null;
        }
    }
}
