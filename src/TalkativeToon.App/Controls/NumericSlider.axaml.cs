using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using TalkativeToon.Core.Validation;

namespace TalkativeToon.App.Controls;

/// <summary>
/// Reusable slider paired with a strictly-numeric TextBox.
/// Blocks letters/invalid characters on typing and paste, supports values beyond
/// the comfortable slider drag range without coercion, and clamps safely on commit.
/// </summary>
public sealed partial class NumericSlider : UserControl
{
    public static readonly StyledProperty<string> LabelProperty =
        AvaloniaProperty.Register<NumericSlider, string>(nameof(Label), defaultValue: string.Empty);

    public static readonly StyledProperty<string> UnitSuffixProperty =
        AvaloniaProperty.Register<NumericSlider, string>(nameof(UnitSuffix), defaultValue: string.Empty);

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<NumericSlider, double>(nameof(Value), defaultValue: 0.0, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<NumericSlider, double>(nameof(Minimum), defaultValue: 0.0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<NumericSlider, double>(nameof(Maximum), defaultValue: 100.0);

    public static readonly StyledProperty<double> SliderMinimumProperty =
        AvaloniaProperty.Register<NumericSlider, double>(nameof(SliderMinimum), defaultValue: double.NaN);

    public static readonly StyledProperty<double> SliderMaximumProperty =
        AvaloniaProperty.Register<NumericSlider, double>(nameof(SliderMaximum), defaultValue: double.NaN);

    public static readonly StyledProperty<int> DecimalPlacesProperty =
        AvaloniaProperty.Register<NumericSlider, int>(nameof(DecimalPlaces), defaultValue: 2);

    public static readonly StyledProperty<double> TickFrequencyProperty =
        AvaloniaProperty.Register<NumericSlider, double>(nameof(TickFrequency), defaultValue: 0.0);

    private bool _isUpdatingControls;
    private bool _isEditingText;

    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string UnitSuffix
    {
        get => GetValue(UnitSuffixProperty);
        set => SetValue(UnitSuffixProperty, value);
    }

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double SliderMinimum
    {
        get => GetValue(SliderMinimumProperty);
        set => SetValue(SliderMinimumProperty, value);
    }

    public double SliderMaximum
    {
        get => GetValue(SliderMaximumProperty);
        set => SetValue(SliderMaximumProperty, value);
    }

    public int DecimalPlaces
    {
        get => GetValue(DecimalPlacesProperty);
        set => SetValue(DecimalPlacesProperty, value);
    }

    public double TickFrequency
    {
        get => GetValue(TickFrequencyProperty);
        set => SetValue(TickFrequencyProperty, value);
    }

    private double EffectiveSliderMin => double.IsNaN(SliderMinimum) ? Minimum : SliderMinimum;
    private double EffectiveSliderMax => double.IsNaN(SliderMaximum) ? Maximum : SliderMaximum;

    public NumericSlider()
    {
        InitializeComponent();

        ValueSlider.PropertyChanged += OnSliderPropertyChanged;
        ValueBox.PropertyChanged += OnValueBoxPropertyChanged;
        ValueBox.AddHandler(TextInputEvent, OnValueBoxTextInput, RoutingStrategies.Tunnel);
        ValueBox.LostFocus += OnValueBoxLostFocus;
        ValueBox.KeyDown += OnValueBoxKeyDown;

        SyncSliderBounds();
        SyncControlsFromValue(Value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LabelProperty)
        {
            LabelText.Text = Label;
        }
        else if (change.Property == UnitSuffixProperty)
        {
            UnitText.Text = UnitSuffix;
            UnitText.IsVisible = !string.IsNullOrEmpty(UnitSuffix);
        }
        else if (change.Property == MinimumProperty ||
                 change.Property == MaximumProperty ||
                 change.Property == SliderMinimumProperty ||
                 change.Property == SliderMaximumProperty ||
                 change.Property == TickFrequencyProperty)
        {
            SyncSliderBounds();
            SyncControlsFromValue(Value);
        }
        else if (change.Property == ValueProperty || change.Property == DecimalPlacesProperty)
        {
            if (!_isEditingText)
            {
                SyncControlsFromValue(Value);
            }
        }
    }

    private void SyncSliderBounds()
    {
        _isUpdatingControls = true;
        try
        {
            double sMin = EffectiveSliderMin;
            double sMax = Math.Max(sMin + 0.0001, EffectiveSliderMax);
            ValueSlider.Minimum = sMin;
            ValueSlider.Maximum = sMax;
            if (TickFrequency > 0)
            {
                ValueSlider.TickFrequency = TickFrequency;
            }
        }
        finally
        {
            _isUpdatingControls = false;
        }
    }

    private void SyncControlsFromValue(double val)
    {
        if (double.IsNaN(val) || double.IsInfinity(val))
            val = Minimum;

        _isUpdatingControls = true;
        try
        {
            ValueSlider.Value = Math.Clamp(val, EffectiveSliderMin, EffectiveSliderMax);
            ValueBox.Text = NumericInputSanitizer.FormatValue(val, DecimalPlaces);
        }
        finally
        {
            _isUpdatingControls = false;
        }
    }

    private void OnSliderPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_isUpdatingControls || e.Property != Slider.ValueProperty)
            return;

        double sliderVal = ValueSlider.Value;
        double rounded = DecimalPlaces <= 0
            ? Math.Round(sliderVal)
            : Math.Round(sliderVal, DecimalPlaces);

        double clamped = Math.Clamp(rounded, Minimum, Maximum);

        _isUpdatingControls = true;
        try
        {
            Value = clamped;
            ValueBox.Text = NumericInputSanitizer.FormatValue(clamped, DecimalPlaces);
        }
        finally
        {
            _isUpdatingControls = false;
        }
    }

    private void OnValueBoxTextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text))
            return;

        bool allowNegative = Minimum < 0.0;
        bool allowDecimal = DecimalPlaces > 0;
        string cleaned = NumericInputSanitizer.SanitizeText(e.Text, allowNegative, allowDecimal);
        if (string.IsNullOrEmpty(cleaned))
        {
            e.Handled = true;
        }
    }

    private void OnValueBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_isUpdatingControls || e.Property != TextBox.TextProperty)
            return;

        bool allowNegative = Minimum < 0.0;
        bool allowDecimal = DecimalPlaces > 0;
        string raw = ValueBox.Text ?? string.Empty;
        string sanitized = NumericInputSanitizer.SanitizeText(raw, allowNegative, allowDecimal);

        if (!string.Equals(raw, sanitized, StringComparison.Ordinal))
        {
            int caret = Math.Min(ValueBox.CaretIndex, sanitized.Length);
            _isUpdatingControls = true;
            try
            {
                ValueBox.Text = sanitized;
                ValueBox.CaretIndex = caret;
            }
            finally
            {
                _isUpdatingControls = false;
            }
        }

        // Apply live if it parses into a valid number within [Minimum, Maximum]
        if (NumericInputSanitizer.TryParseClamped(sanitized, Minimum, Maximum, allowDecimal, out double parsed) &&
            double.TryParse(sanitized, System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out double exact) &&
            exact >= Minimum && exact <= Maximum)
        {
            _isEditingText = true;
            _isUpdatingControls = true;
            try
            {
                Value = parsed;
                ValueSlider.Value = Math.Clamp(parsed, EffectiveSliderMin, EffectiveSliderMax);
            }
            finally
            {
                _isUpdatingControls = false;
                _isEditingText = false;
            }
        }
    }

    public void CommitTextInput()
    {
        bool allowDecimal = DecimalPlaces > 0;
        if (NumericInputSanitizer.TryParseClamped(ValueBox.Text, Minimum, Maximum, allowDecimal, out double clamped))
        {
            Value = clamped;
            SyncControlsFromValue(clamped);
        }
        else
        {
            // Revert invalid/empty/incomplete text (e.g. "", "-", ".") back to current valid Value
            SyncControlsFromValue(Value);
        }
    }

    private void OnValueBoxLostFocus(object? sender, RoutedEventArgs e) => CommitTextInput();

    private void OnValueBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitTextInput();
            e.Handled = true;
        }
    }
}
