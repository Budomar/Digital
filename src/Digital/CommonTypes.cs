using System.ComponentModel;

namespace Digital
{
    public class ColumnConfig
    {
        public string Id { get; set; } = "";
        public string Header { get; set; } = "";
        public string Display { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public string FilterType { get; set; } = "";
        public ColumnDataType DataType { get; set; }
        public bool IsEnabled { get; set; } = false;
    }

    public enum ColumnDataType { DropDown, Text }

    public class ProductItem : INotifyPropertyChanged
    {
        public string Id { get; set; } = "";
        public string Article { get; set; } = "";
        public string Name { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Type { get; set; } = "";
        public double? Power { get; set; }
        public double? Weight { get; set; }
        public double? WeightGross { get; set; }
        public double? HeightMm { get; set; }
        public double? LengthMm { get; set; }
        public double? DepthMm { get; set; }
        public double? HeatOutputW { get; set; }
        public double? VolumeL { get; set; }
        public double? Efficiency { get; set; }
        public string Options { get; set; } = "";
        public string Layer { get; set; } = "";
        public string GTIN { get; set; } = "";
        public int? Circuits { get; set; }
        public string CombustionChamber { get; set; } = "";
        public string HeatExchanger { get; set; } = "";
        public string FlueType { get; set; } = "";
        public bool IsCondensational { get; set; }
        public double Price { get; set; }
        public string Status { get; set; } = "";

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}