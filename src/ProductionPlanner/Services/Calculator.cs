namespace ProductionPlanner.Services;

public static class Calculator
{
    public static double CalculateAreaCost(double widthMm, double heightMm,
        int quantity, double pricePerSheet, double wastePercent, double sheetAreaM2 = 5.76)
    {
        if (widthMm <= 0 || heightMm <= 0 || quantity <= 0 || pricePerSheet < 0 ||
            wastePercent < 0 || wastePercent > 100 || sheetAreaM2 <= 0)
            throw new ArgumentException("Проверьте размеры, количество, цену и процент отходов (0–100).");

        var area = (widthMm / 1000.0) * (heightMm / 1000.0) * quantity;
        var requiredArea = area * (1 + wastePercent / 100.0);
        var sheets = Math.Ceiling(requiredArea / sheetAreaM2);
        return sheets * pricePerSheet;
    }
}
