using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace FlyScreen.Ui.Controls;

/// <summary>直线圆点加载条（对标 HandyControl LoadingLine）。</summary>
public class LoadingLine : LoadingBase
{
    private const double MoveLength = 80;
    private const double UniformScale = 0.6;

    static LoadingLine()
    {
        DotDiameterProperty.OverrideMetadata(typeof(LoadingLine),
            new FrameworkPropertyMetadata(5d, FrameworkPropertyMetadataOptions.AffectsMeasure,
                (d, _) => ((LoadingBase)d).RequestUpdateDots(force: true)));
    }

    public LoadingLine()
    {
        SetBinding(HeightProperty, new Binding(nameof(DotDiameter)) { Source = this });
        MinWidth = 120;
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    protected sealed override void UpdateDots()
    {
        var dotCount = DotCount;
        var dotInterval = DotInterval;
        var dotDiameter = DotDiameter;
        var dotSpeed = Math.Max(0.2, DotSpeed);
        var dotDelayTime = DotDelayTime;

        if (dotCount < 1) return;

        Storyboard?.Stop();
        PrivateCanvas.Children.Clear();

        var centerWidth = dotDiameter * dotCount + dotInterval * (dotCount - 1) + MoveLength;
        var width = ActualWidth > 1 ? ActualWidth : Math.Max(MinWidth, centerWidth + MoveLength);
        PrivateCanvas.Width = width;
        PrivateCanvas.Height = Math.Max(dotDiameter, 1);

        var speedDownLength = (width - MoveLength) / 2;
        var speedUniformLength = centerWidth / 2;

        Storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

        for (var i = 0; i < dotCount; i++)
        {
            var ellipse = CreateEllipse(i, dotInterval, dotDiameter);

            var frames = new ThicknessAnimationUsingKeyFrames
            {
                BeginTime = TimeSpan.FromMilliseconds(dotDelayTime * i)
            };
            frames.KeyFrames.Add(new LinearThicknessKeyFrame
            {
                Value = new Thickness(ellipse.Margin.Left, 0, 0, 0),
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero)
            });
            frames.KeyFrames.Add(new EasingThicknessKeyFrame
            {
                EasingFunction = new PowerEase { EasingMode = EasingMode.EaseOut },
                Value = new Thickness(speedDownLength + ellipse.Margin.Left, 0, 0, 0),
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (1 - UniformScale) / 2))
            });
            frames.KeyFrames.Add(new LinearThicknessKeyFrame
            {
                Value = new Thickness(speedDownLength + speedUniformLength + ellipse.Margin.Left, 0, 0, 0),
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (1 + UniformScale) / 2))
            });
            frames.KeyFrames.Add(new EasingThicknessKeyFrame
            {
                EasingFunction = new PowerEase { EasingMode = EasingMode.EaseIn },
                Value = new Thickness(width + ellipse.Margin.Left + speedUniformLength, 0, 0, 0),
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed))
            });

            Storyboard.SetTarget(frames, ellipse);
            Storyboard.SetTargetProperty(frames, new PropertyPath(MarginProperty));
            Storyboard.Children.Add(frames);
            PrivateCanvas.Children.Add(ellipse);
        }

        Storyboard.Begin(PrivateCanvas, isControllable: true);
        if (!IsRunning)
            Storyboard.Pause(PrivateCanvas);
    }

    private Ellipse CreateEllipse(int index, double dotInterval, double dotDiameter)
    {
        var ellipse = base.CreateEllipse(index);
        ellipse.HorizontalAlignment = HorizontalAlignment.Left;
        ellipse.VerticalAlignment = VerticalAlignment.Top;
        ellipse.Margin = new Thickness(-(dotInterval + dotDiameter) * index, 0, 0, 0);
        return ellipse;
    }
}
