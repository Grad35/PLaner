using Microsoft.Data.Sqlite;
using ProductionPlanner.Data;
using ProductionPlanner.Services;

namespace ProductionPlanner.UI;

public class MainForm : Form
{
    private readonly DataGridView ordersGrid = Grid();
    private readonly DataGridView materialsGrid = Grid();
    private readonly DataGridView stagesGrid = Grid();
    private readonly DataGridView reportGrid = Grid();

    public MainForm()
    {
        Text = "Планировщик производства и раскроя материалов";
        Width = 1120; Height = 720; MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9);
        BackColor = Color.FromArgb(245, 247, 250);

        var header = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.FromArgb(31, 47, 70) };
        header.Controls.Add(new Label {
            Text = "ПЛАНИРОВЩИК ПРОИЗВОДСТВА", ForeColor = Color.White,
            Font = new Font("Segoe UI", 17, FontStyle.Bold), AutoSize = true, Location = new Point(24, 20)
        });
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6), Margin = Padding.Empty };
        tabs.TabPages.Add(BuildOrdersTab());
        tabs.TabPages.Add(BuildWarehouseTab());
        tabs.TabPages.Add(BuildProductionTab());
        tabs.TabPages.Add(BuildCalculatorTab());
        tabs.TabPages.Add(BuildReportsTab());

        // Единый корневой контейнер исключает наложение шапки на вкладки.
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Dock = DockStyle.Fill;
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(tabs, 0, 1);
        Controls.Add(layout);
        RefreshAll();
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false, BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None, RowHeadersVisible = false
    };

    private TabPage BuildOrdersTab()
    {
        var page = new TabPage("Заказы");
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 116, Padding = new Padding(12), WrapContents = true, BackColor = Color.FromArgb(245, 247, 250), AutoScroll = true };
        var customer = Field("Клиент", 140);
        var product = Field("Изделие", 140);
        var qty = NumberField("Кол-во", 1, 100000, 1);
        var width = NumberField("Ширина, мм", 1, 100000, 600);
        var height = NumberField("Высота, мм", 1, 100000, 800);
        var cost = NumberField("Себестоимость, ₽", 0, 100000000, 0);
        top.Controls.AddRange(new Control[] {
            FieldBlock("Клиент", customer, 145),
            FieldBlock("Изделие", product, 145),
            FieldBlock("Количество", qty, 112),
            FieldBlock("Ширина, мм", width, 112),
            FieldBlock("Высота, мм", height, 112),
            FieldBlock("Себестоимость, ₽", cost, 145)
        });
        var add = new Button { Text = "Добавить заказ", AutoSize = true, Height = 32, Margin = new Padding(8, 24, 4, 4) };
        add.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(customer.Text) || string.IsNullOrWhiteSpace(product.Text))
            { MessageBox.Show("Заполните клиента и изделие."); return; }
            ProductionService.CreateOrder(customer.Text.Trim(), product.Text.Trim(), (int)qty.Value,
                (double)width.Value, (double)height.Value, (double)cost.Value);
            RefreshAll();
        };
        top.Controls.Add(add);
        page.Controls.Add(ordersGrid); page.Controls.Add(top);
        return page;
    }

    private TabPage BuildWarehouseTab()
    {
        var page = new TabPage("Склад");
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 105, Padding = new Padding(12), WrapContents = true, BackColor = Color.FromArgb(245, 247, 250), AutoScroll = true };
        var name = Field("Материал", 150);
        var unit = Field("Ед. изм.", 70); unit.Text = "шт.";
        var quantity = NumberField("Начальный остаток", 0, 10000000, 0);
        var price = NumberField("Цена за ед., ₽", 0, 10000000, 0);
        var min = NumberField("Мин. остаток", 0, 10000000, 0);
        top.Controls.AddRange(new Control[] {
            FieldBlock("Материал", name, 155),
            FieldBlock("Единица измерения", unit, 110),
            FieldBlock("Начальный остаток", quantity, 135),
            FieldBlock("Цена за единицу, ₽", price, 135),
            FieldBlock("Минимальный остаток", min, 145)
        });
        var add = new Button { Text = "Добавить материал", AutoSize = true, Height = 32, Margin = new Padding(6, 24, 4, 4) };
        add.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(unit.Text))
            { MessageBox.Show("Укажите название и единицу измерения."); return; }
            ProductionService.AddMaterial(name.Text.Trim(), unit.Text.Trim(), (double)quantity.Value,
                (double)price.Value, (double)min.Value);
            RefreshAll();
        };
        top.Controls.Add(add);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8) };
        var receipt = new Button { Text = "Принять на склад", AutoSize = true };
        receipt.Click += (_, _) => MaterialMovement(true);
        var expense = new Button { Text = "Списать материал", AutoSize = true };
        expense.Click += (_, _) => MaterialMovement(false);
        actions.Controls.AddRange(new Control[] { receipt, expense });
        page.Controls.Add(materialsGrid); page.Controls.Add(actions); page.Controls.Add(top);
        return page;
    }

    private TabPage BuildProductionTab()
    {
        var page = new TabPage("Производство");
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(8) };
        var status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        status.Items.AddRange(new[] { "Ожидает", "В работе", "Готово" }); status.SelectedIndex = 1;
        var update = new Button { Text = "Изменить этап", AutoSize = true };
        update.Click += (_, _) =>
        {
            if (stagesGrid.CurrentRow == null) return;
            var id = Convert.ToInt64(stagesGrid.CurrentRow.Cells["Id"].Value);
            ProductionService.UpdateStage(id, status.Text);
            RefreshAll();
        };
        top.Controls.AddRange(new Control[] {
            new Label { Text = "Новый статус:", AutoSize = true, Margin = new Padding(4, 8, 0, 0) }, status, update
        });
        page.Controls.Add(stagesGrid); page.Controls.Add(top);
        return page;
    }

    private TabPage BuildCalculatorTab()
    {
        var page = new TabPage("Калькулятор");
        var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 180, Padding = new Padding(18), WrapContents = true, AutoScroll = true };
        var w = NumberField("Ширина детали, мм", 1, 100000, 600);
        var h = NumberField("Высота детали, мм", 1, 100000, 800);
        var q = NumberField("Количество", 1, 100000, 4);
        var price = NumberField("Цена листа, ₽", 0, 10000000, 1850);
        var waste = NumberField("Отходы, %", 0, 100, 10);
        var result = new Label { AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.DarkGreen, Margin = new Padding(10, 28, 4, 4) };
        var calc = new Button { Text = "Рассчитать", AutoSize = true, Height = 32, Margin = new Padding(8, 24, 4, 4) };
        calc.Click += (_, _) =>
        {
            try
            {
                var cost = Calculator.CalculateAreaCost((double)w.Value, (double)h.Value, (int)q.Value,
                    (double)price.Value, (double)waste.Value);
                result.Text = $"Ориентировочная стоимость материала: {cost:N2} ₽";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка расчёта"); }
        };
        panel.Controls.AddRange(new Control[] {
            FieldBlock("Ширина детали, мм", w, 145),
            FieldBlock("Высота детали, мм", h, 145),
            FieldBlock("Количество", q, 112),
            FieldBlock("Цена листа, ₽", price, 125),
            FieldBlock("Отходы, %", waste, 112),
            calc,
            result
        });
        var hint = new Label { Dock = DockStyle.Top, Height = 70, Padding = new Padding(18, 4, 18, 4),
            Text = "Упрощённая оценка по площади: площадь детали умножается на количество и запас отходов, затем округляется до целого числа листов. Для реального раскроя с учётом пропила и расположения деталей нужен отдельный алгоритм." };
        page.Controls.Add(hint); page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildReportsTab()
    {
        var page = new TabPage("Отчёты");
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        var refresh = new Button { Text = "Обновить отчёт", AutoSize = true };
        refresh.Click += (_, _) => LoadReports();
        top.Controls.Add(refresh);
        page.Controls.Add(reportGrid); page.Controls.Add(top);
        return page;
    }

    private void MaterialMovement(bool receipt)
    {
        if (materialsGrid.CurrentRow == null) { MessageBox.Show("Выберите материал в таблице."); return; }
        var id = Convert.ToInt64(materialsGrid.CurrentRow.Cells["Id"].Value);
        var value = PromptNumber(receipt ? "Количество поступления:" : "Количество списания:");
        if (value == null) return;
        try
        {
            if (receipt) ProductionService.ReceiveMaterial(id, value.Value, "Ручное поступление");
            else ProductionService.ConsumeMaterial(id, value.Value, "Ручное списание");
            RefreshAll();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Операция не выполнена"); }
    }

    private static double? PromptNumber(string caption)
    {
        using var form = new Form { Text = caption, Width = 300, Height = 145,
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
        var input = new NumericUpDown { Minimum = 0.01M, Maximum = 10000000, DecimalPlaces = 2,
            Width = 240, Location = new Point(16, 12) };
        var ok = new Button { Text = "ОК", DialogResult = DialogResult.OK, Location = new Point(16, 52) };
        form.Controls.AddRange(new Control[] { input, ok }); form.AcceptButton = ok;
        return form.ShowDialog() == DialogResult.OK ? (double)input.Value : null;
    }

    private void RefreshAll()
    {
        LoadOrders(); LoadMaterials(); LoadStages(); LoadReports();
    }

    private void LoadOrders()
    {
        using var c = Database.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, Customer AS Клиент, Product AS Изделие, Quantity AS Количество, Width AS 'Ширина мм', Height AS 'Высота мм', Status AS Статус, CreatedAt AS 'Создан', PlannedCost AS 'Плановая себестоимость ₽' FROM Orders ORDER BY Id DESC;";
        Fill(ordersGrid, cmd);
    }

    private void LoadMaterials()
    {
        using var c = Database.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, Name AS Материал, Unit AS Единица, Quantity AS Остаток, UnitPrice AS 'Цена за единицу ₽', MinQuantity AS 'Мин. остаток', CASE WHEN Quantity <= MinQuantity THEN 'Пополнить' ELSE 'Достаточно' END AS Состояние FROM Materials ORDER BY Name;";
        Fill(materialsGrid, cmd);
    }

    private void LoadStages()
    {
        using var c = Database.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT s.Id, o.Id AS 'Заказ №', o.Customer AS Клиент, o.Product AS Изделие, s.Stage AS Этап, s.Status AS Статус FROM ProductionStages s JOIN Orders o ON o.Id=s.OrderId ORDER BY o.Id DESC, s.Id;";
        Fill(stagesGrid, cmd);
    }

    private void LoadReports()
    {
        using var c = Database.Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = """
        SELECT
          (SELECT COUNT(*) FROM Orders) AS 'Всего заказов',
          (SELECT COUNT(*) FROM Orders WHERE Status <> 'Готов') AS 'Заказов не завершено',
          (SELECT ROUND(COALESCE(SUM(PlannedCost),0),2) FROM Orders) AS 'Плановая себестоимость, ₽',
          (SELECT COUNT(*) FROM Materials WHERE Quantity <= MinQuantity) AS 'Материалов требуют пополнения',
          (SELECT COUNT(*) FROM ProductionStages WHERE Status='Готово') AS 'Завершено этапов';
        """;
        Fill(reportGrid, cmd);
    }

    private static void Fill(DataGridView grid, SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var table = new System.Data.DataTable();
        table.Load(reader);
        grid.DataSource = table;
    }

    private static Panel FieldBlock(string label, Control input, int width)
    {
        var block = new Panel
        {
            Width = width,
            Height = 62,
            Margin = new Padding(5, 4, 5, 4)
        };
        var caption = new Label
        {
            Text = label,
            Dock = DockStyle.Top,
            Height = 22,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(55, 65, 81)
        };
        input.Dock = DockStyle.Top;
        input.Margin = Padding.Empty;
        input.Width = width - 4;
        block.Controls.Add(input);
        block.Controls.Add(caption);
        return block;
    }

    private static TextBox Field(string label, int width)
        => new() { Width = width, Margin = Padding.Empty };

    private static NumericUpDown NumberField(string label, decimal min, decimal max, decimal value)
        => new() { Width = 112, Minimum = min, Maximum = max, Value = value,
            DecimalPlaces = 2, ThousandsSeparator = true, Margin = Padding.Empty, AccessibleName = label };
}
