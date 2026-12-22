using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FluentAssertions;
using TalkativeToon.App.Controls;

namespace TalkativeToon.Tests.Integration;

public sealed class NumericSliderIntegrationTests
{
    [AvaloniaFact]
    public void NumericSlider_ShouldBlockLettersAllowExtendedScalesAndAvoidSliderCoercion()
    {
        var slider = new NumericSlider
        {
            Label = "Mouth Scale X",
            UnitSuffix = "x",
            Minimum = 0.01,
            Maximum = 20.0,
            SliderMinimum = 0.05,
            SliderMaximum = 5.0,
            DecimalPlaces = 2,
            Value = 1.0
        };

        var window = new Window { Content = slider };
        window.Show();

        var box = slider.FindControl<TextBox>("ValueBox")!;
        var innerSlider = slider.FindControl<Slider>("ValueSlider")!;

        box.Text.Should().Be("1.00");

        // 1. Typing only letters is stripped immediately; commit reverts to previous valid Value (1.0)
        box.Text = "abcXYZ";
        box.Text.Should().BeEmpty();
        slider.CommitTextInput();
        slider.Value.Should().Be(1.0);
        box.Text.Should().Be("1.00");

        // 2. Typing mixed letters + Spanish comma decimal below old 0.2 limit -> 0.04 works!
        box.Text = "zz0,04kk";
        box.Text.Should().Be("0.04");
        slider.Value.Should().BeApproximately(0.04, 1e-6);

        // 3. Typing 8.5 (above SliderMaximum = 5.0) must NOT be coerced down by the slider!
        box.Text = "8.5";
        slider.Value.Should().BeApproximately(8.5, 1e-6);
        innerSlider.Value.Should().BeApproximately(5.0, 1e-6); // slider thumb clamps visually
        slider.Value.Should().BeApproximately(8.5, 1e-6);      // actual Value preserved!

        // 4. Typing negative on non-negative scale strips '-'
        box.Text = "-2.5";
        box.Text.Should().Be("2.5");
        slider.Value.Should().BeApproximately(2.5, 1e-6);

        // 5. Typing huge number clamps to Maximum on commit
        box.Text = "9999";
        slider.CommitTextInput();
        slider.Value.Should().Be(20.0);
        box.Text.Should().Be("20.00");

        // 6. Dragging slider updates Value and formatted TextBox
        innerSlider.Value = 2.345;
        slider.Value.Should().BeApproximately(2.35, 1e-6);
        box.Text.Should().Be("2.35");

        window.Close();
    }

    [AvaloniaFact]
    public void NumericSlider_IntegerMode_ShouldRejectDecimalsAndAllowNegativeWhenMinNegative()
    {
        var slider = new NumericSlider
        {
            Label = "Offset X",
            UnitSuffix = "px",
            Minimum = -5000,
            Maximum = 5000,
            SliderMinimum = -200,
            SliderMaximum = 200,
            DecimalPlaces = 0,
            Value = 0
        };

        var window = new Window { Content = slider };
        window.Show();

        var box = slider.FindControl<TextBox>("ValueBox")!;

        box.Text = "-1250";
        slider.Value.Should().Be(-1250);

        box.Text = "12.5"; // decimal stripped in integer mode
        box.Text.Should().Be("125");
        slider.Value.Should().Be(125);

        box.Text = "-"; // incomplete sign reverts cleanly on commit
        slider.CommitTextInput();
        slider.Value.Should().Be(125);
        box.Text.Should().Be("125");

        window.Close();
    }
}
