using System;
using System.Data;
using System.Windows.Forms;

namespace ERPSalesInvoice
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        // Global variables
        private DataTable cartItems = new DataTable();
        private int? currentInvoiceID = null; // For Edit functionality

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadCustomers();
            LoadProducts();
            GenerateInvoiceNumber();
            InitializeCartTable();
        }

        private void LoadCustomers()
        {
            try
            {
                string query = "SELECT CustomerID, CustomerName FROM Customers";
                DataTable dt = DBHelper.ExecuteQuery(query);
                cmbCustomer.DataSource = dt;
                cmbCustomer.DisplayMember = "CustomerName";
                cmbCustomer.ValueMember = "CustomerID";
                cmbCustomer.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading customers: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProducts()
        {
            try
            {
                string query = "SELECT ProductID, ProductName, Price FROM Products";
                DataTable dt = DBHelper.ExecuteQuery(query);
                cmbProduct.DataSource = dt;
                cmbProduct.DisplayMember = "ProductName";
                cmbProduct.ValueMember = "ProductID";
                cmbProduct.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading products: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GenerateInvoiceNumber()
        {
            try
            {
                string query = "SELECT ISNULL(MAX(InvoiceID), 0) + 1 FROM Invoices";
                object result = DBHelper.ExecuteScalar(query);
                int nextID = Convert.ToInt32(result);
                txtInvoiceNumber.Text = "INV-" + nextID.ToString("D4");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating invoice number: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtInvoiceNumber.Text = "INV-0001";
            }
        }

        private void InitializeCartTable()
        {
            cartItems.Columns.Add("ProductID", typeof(int));
            cartItems.Columns.Add("ProductName", typeof(string));
            cartItems.Columns.Add("Quantity", typeof(int));
            cartItems.Columns.Add("UnitPrice", typeof(decimal));
            cartItems.Columns.Add("TotalPrice", typeof(decimal));

            dgvItems.DataSource = cartItems;

            // Hide ProductID column
            if (dgvItems.Columns["ProductID"] != null)
                dgvItems.Columns["ProductID"].Visible = false;

            // Allow editing Quantity only
            dgvItems.Columns["ProductName"].ReadOnly = true;
            dgvItems.Columns["Quantity"].ReadOnly = false;  // Editable
            dgvItems.Columns["UnitPrice"].ReadOnly = true;
            dgvItems.Columns["TotalPrice"].ReadOnly = true;

            // General settings
            dgvItems.AllowUserToAddRows = false;
            dgvItems.AllowUserToDeleteRows = false;
            dgvItems.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Event to recalculate Total when Quantity is edited
            dgvItems.CellValueChanged += DgvItems_CellValueChanged;
        }

        // Recalculate Total when Quantity is changed
        private void DgvItems_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                // Make sure it's the Quantity column
                if (e.RowIndex >= 0 && dgvItems.Columns[e.ColumnIndex].Name == "Quantity")
                {
                    DataGridViewRow row = dgvItems.Rows[e.RowIndex];

                    // Validate quantity
                    if (int.TryParse(row.Cells["Quantity"].Value?.ToString(), out int quantity) && quantity > 0)
                    {
                        decimal unitPrice = Convert.ToDecimal(row.Cells["UnitPrice"].Value);
                        decimal newTotal = unitPrice * quantity;

                        // Update Total in grid
                        row.Cells["TotalPrice"].Value = newTotal;

                        // Update Total in DataTable
                        DataRow dataRow = cartItems.Rows[e.RowIndex];
                        dataRow["Quantity"] = quantity;
                        dataRow["TotalPrice"] = newTotal;

                        // Update Grand Total
                        CalculateGrandTotal();
                    }
                    else
                    {
                        MessageBox.Show("Please enter a valid quantity (number greater than 0)", "Warning",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        // Restore old value
                        row.Cells["Quantity"].Value = cartItems.Rows[e.RowIndex]["Quantity"];
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error editing: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void cmbProduct_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbProduct.SelectedIndex != -1)
            {
                DataRowView selectedRow = (DataRowView)cmbProduct.SelectedItem;
                decimal price = Convert.ToDecimal(selectedRow["Price"]);
                txtPrice.Text = price.ToString("0.00");
            }
            else
            {
                txtPrice.Text = "0.00";
            }
        }

        private void btnAddItem_Click(object sender, EventArgs e)
        {
            try
            {
                if (cmbProduct.SelectedIndex == -1)
                {
                    MessageBox.Show("Please select a product", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtQuantity.Text) ||
                    !int.TryParse(txtQuantity.Text, out int quantity) ||
                    quantity <= 0)
                {
                    MessageBox.Show("Please enter a valid quantity", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DataRowView selectedRow = (DataRowView)cmbProduct.SelectedItem;
                int productID = Convert.ToInt32(selectedRow["ProductID"]);
                string productName = selectedRow["ProductName"].ToString();
                decimal unitPrice = Convert.ToDecimal(selectedRow["Price"]);
                decimal totalPrice = unitPrice * quantity;

                bool productExists = false;
                foreach (DataRow row in cartItems.Rows)
                {
                    if (Convert.ToInt32(row["ProductID"]) == productID)
                    {
                        int oldQuantity = Convert.ToInt32(row["Quantity"]);
                        row["Quantity"] = oldQuantity + quantity;
                        row["TotalPrice"] = Convert.ToDecimal(row["UnitPrice"]) *
                                           Convert.ToInt32(row["Quantity"]);
                        productExists = true;
                        break;
                    }
                }

                if (!productExists)
                {
                    DataRow newRow = cartItems.NewRow();
                    newRow["ProductID"] = productID;
                    newRow["ProductName"] = productName;
                    newRow["Quantity"] = quantity;
                    newRow["UnitPrice"] = unitPrice;
                    newRow["TotalPrice"] = totalPrice;
                    cartItems.Rows.Add(newRow);
                }

                CalculateGrandTotal();
                cmbProduct.SelectedIndex = -1;
                txtQuantity.Text = "1";
                txtPrice.Text = "0.00";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding product: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CalculateGrandTotal()
        {
            decimal total = 0;
            foreach (DataRow row in cartItems.Rows)
            {
                total += Convert.ToDecimal(row["TotalPrice"]);
            }
            lblTotal.Text = total.ToString("0.00");
        }

        // Load invoice for editing
        private void btnLoadInvoice_Click(object sender, EventArgs e)
        {
            try
            {
                string invoiceNumber = txtInvoiceNumber.Text.Trim();

                if (string.IsNullOrEmpty(invoiceNumber))
                {
                    MessageBox.Show("Please enter invoice number", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string query = $@"
                    SELECT InvoiceID, CustomerID, InvoiceDate, TotalAmount 
                    FROM Invoices 
                    WHERE InvoiceNumber = '{invoiceNumber}'";

                DataTable dtInvoice = DBHelper.ExecuteQuery(query);

                if (dtInvoice.Rows.Count == 0)
                {
                    MessageBox.Show("Invoice not found!", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                DataRow invoice = dtInvoice.Rows[0];
                currentInvoiceID = Convert.ToInt32(invoice["InvoiceID"]);
                cmbCustomer.SelectedValue = invoice["CustomerID"];
                dtpInvoiceDate.Value = Convert.ToDateTime(invoice["InvoiceDate"]);

                string itemsQuery = $@"
                    SELECT i.ProductID, p.ProductName, i.Quantity, i.UnitPrice, i.TotalPrice
                    FROM InvoiceItems i
                    INNER JOIN Products p ON i.ProductID = p.ProductID
                    WHERE i.InvoiceID = {currentInvoiceID}";

                DataTable dtItems = DBHelper.ExecuteQuery(itemsQuery);
                cartItems.Clear();

                foreach (DataRow item in dtItems.Rows)
                {
                    DataRow newRow = cartItems.NewRow();
                    newRow["ProductID"] = item["ProductID"];
                    newRow["ProductName"] = item["ProductName"];
                    newRow["Quantity"] = item["Quantity"];
                    newRow["UnitPrice"] = item["UnitPrice"];
                    newRow["TotalPrice"] = item["TotalPrice"];
                    cartItems.Rows.Add(newRow);
                }

                CalculateGrandTotal();
                MessageBox.Show("Invoice loaded successfully! ✓\nYou can now edit and save", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading invoice: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Save 
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (cmbCustomer.SelectedIndex == -1)
                {
                    MessageBox.Show("Please select a customer", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cartItems.Rows.Count == 0)
                {
                    MessageBox.Show("Please add at least one product", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int customerID = Convert.ToInt32(cmbCustomer.SelectedValue);
                string invoiceNumber = txtInvoiceNumber.Text;
                DateTime invoiceDate = dtpInvoiceDate.Value;
                decimal totalAmount = Convert.ToDecimal(lblTotal.Text);
                int invoiceID;

                if (currentInvoiceID.HasValue)
                {
                    // Edit existing invoice
                    invoiceID = currentInvoiceID.Value;
                    string updateInvoiceQuery = $@"
                        UPDATE Invoices 
                        SET CustomerID = {customerID}, 
                            InvoiceDate = '{invoiceDate:yyyy-MM-dd}', 
                            TotalAmount = {totalAmount}
                        WHERE InvoiceID = {invoiceID}";
                    DBHelper.ExecuteNonQuery(updateInvoiceQuery);

                    string deleteItemsQuery = $"DELETE FROM InvoiceItems WHERE InvoiceID = {invoiceID}";
                    DBHelper.ExecuteNonQuery(deleteItemsQuery);

                    MessageBox.Show("Invoice updated successfully! ✓", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // Create new invoice
                    string insertInvoiceQuery = $@"
                        INSERT INTO Invoices (InvoiceNumber, CustomerID, InvoiceDate, TotalAmount)
                        VALUES ('{invoiceNumber}', {customerID}, '{invoiceDate:yyyy-MM-dd}', {totalAmount});
                        SELECT SCOPE_IDENTITY();";
                    object result = DBHelper.ExecuteScalar(insertInvoiceQuery);
                    invoiceID = Convert.ToInt32(result);

                    MessageBox.Show("Invoice saved successfully! ✓", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                foreach (DataRow row in cartItems.Rows)
                {
                    int productID = Convert.ToInt32(row["ProductID"]);
                    int quantity = Convert.ToInt32(row["Quantity"]);
                    decimal unitPrice = Convert.ToDecimal(row["UnitPrice"]);
                    decimal totalPrice = Convert.ToDecimal(row["TotalPrice"]);

                    string insertItemQuery = $@"
                        INSERT INTO InvoiceItems (InvoiceID, ProductID, Quantity, UnitPrice, TotalPrice)
                        VALUES ({invoiceID}, {productID}, {quantity}, {unitPrice}, {totalPrice})";
                    DBHelper.ExecuteNonQuery(insertItemQuery);
                }

                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving invoice: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvItems.SelectedRows.Count == 0)
                {
                    MessageBox.Show("Please select a row to delete", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult result = MessageBox.Show(
                    "Are you sure you want to delete this product from the invoice?",
                    "Confirm Delete",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    int selectedIndex = dgvItems.SelectedRows[0].Index;
                    cartItems.Rows[selectedIndex].Delete();
                    CalculateGrandTotal();
                    MessageBox.Show("Product deleted successfully", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting product: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearForm()
        {
            currentInvoiceID = null;
            cmbCustomer.SelectedIndex = -1;
            cmbProduct.SelectedIndex = -1;
            txtQuantity.Text = "1";
            txtPrice.Text = "0.00";
            cartItems.Clear();
            lblTotal.Text = "0.00";
            GenerateInvoiceNumber();
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }
    }
}