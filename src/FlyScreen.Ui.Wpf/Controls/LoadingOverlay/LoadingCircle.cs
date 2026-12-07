using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FlyScreen.Ui.Controls;

/// <summary>环形圆点加载条（对标 HandyControl LoadingCircle）。</summary>
public class LoadingCircle : LoadingBase
{
    public static readonly DependencyProperty DotOffSetProperty =
        DependencyProperty.Register(nameof(DotOffSet), typeof(double), typeof(LoadingCircle),
            new FrameworkPropertyMetadata(60d, OnCircleParamChanged));

    public static readonly DependencyProperty NeedHiddenProperty =
        DependencyProperty.Register(nameof(NeedHidden), typeof(bool), typeof(LoadingCircle),
            new FrameworkPropertyMetadata(true, OnCircleParamChanged));

    public double DotOffSet
    {
        get => (double)GetValue(DotOffSetProperty);
        set => SetValue(DotOffSetProperty, value);
    }

    public bool NeedHidden
    {
        get => (bool)GetValue(NeedHiddenProperty);
        set => SetValue(NeedHiddenProperty, value);
    }

    static LoadingCircle()
    {
        DotSpeedProperty.OverrideMetadata(typeof(LoadingCircle),
            new FrameworkPropertyMetadata(4d, OnCircleParamChanged));
        DotDelayTimeProperty.OverrideMetadata(typeof(LoadingCircle),
            new FrameworkPropertyMetadata(90d, OnCircleParamChanged));
        DotDiameterProperty.OverrideMetadata(typeof(LoadingCircle),
            new FrameworkPropertyMetadata(5d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnCircleParamChanged));
        DotIntervalProperty.OverrideMetadata(typeof(LoadingCircle),
            new FrameworkPropertyMetadata(30d, OnCircleParamChanged));
    }

    public LoadingCircle()
    {
        Width = 40;
        Height = 40;
    }

    private static void OnCircleParamChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingCircle circle)
            circle.RequestUpdateDots(force: true);
    }

    protected sealed override void UpdateDots()
    {
        var dotCount = DotCount;
        var dotInterval = DotInterval;
        var dotSpeed = Math.Max(0.2, DotSpeed);
        var dotDelayTime = DotDelayTime;
        var needHidden = NeedHidden;

        if (dotCount < 1) return;

        Storyboard?.Stop();
        PrivateCanvas.Children.Clear();

        var size = Math.Max(ActualWidth, ActualHeight);
        if (size < 1) size = Math.Max(Width, Height);
        if (size < 1) size = 40;
        PrivateCanvas.Width = size;
        PrivateCanvas.Height = size;

        Storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

        for (var i = 0; i < dotCount; i++)
        {
            var border = CreateBorder(i, dotInterval, needHidden);
            var framesMove = new DoubleAnimationUsingKeyFrames
            {
                BeginTime = TimeSpan.FromMilliseconds(dotDelayTime * i)
            };
            var subAngle = -dotInterval * i;

            framesMove.KeyFrames.Add(new LinearDoubleKeyFrame
            {
                Value = 0 + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero)
            });
            framesMove.KeyFrames.Add(new EasingDoubleKeyFrame
            {
                EasingFunction = new PowerEase { EasingMode = EasingMode.EaseOut },
                Value = 180 + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (0.75 / 7)))
            });
            framesMove.KeyFrames.Add(new LinearDoubleKeyFrame
            {
                Value = 180 + DotOffSet + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (2.75 / 7)))
            });
            framesMove.KeyFrames.Add(new EasingDoubleKeyFrame
            {
                EasingFunction = new PowerEase { EasingMode = EasingMode.EaseIn },
                Value = 360 + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (3.5 / 7)))
            });
            framesMove.KeyFrames.Add(new EasingDoubleKeyFrame
            {
                EasingFunction = new PowerEase { EasingMode = EasingMode.EaseOut },
                Value = 540 + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (4.25 / 7)))
            });
            framesMove.KeyFrames.Add(new LinearDoubleKeyFrame
            {
                Value = 540 + DotOffSet + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed * (6.25 / 7)))
            });
            framesMove.KeyFrames.Add(new EasingDoubleKeyFrame
            {
                EasingFunction = new PowerEase { EasingMode = EasingMode.EaseIn },
                Value = 720 + subAngle,
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed))
            });

            Storyboard.SetTarget(framesMove, border);
            Storyboard.SetTargetProperty(framesMove,
                new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(RotateTransform.Angle)"));
            Storyboard.Children.Add(framesMove);

            if (needHidden)
            {
                var framesVisibility = new ObjectAnimationUsingKeyFrames
                {
                    BeginTime = TimeSpan.FromMilliseconds(dotDelayTime * i)
                };
                framesVisibility.KeyFrames.Add(new DiscreteObjectKeyFrame
                {
                    Value = Visibility.Visible,
                    KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero)
                });
                framesVisibility.KeyFrames.Add(new DiscreteObjectKeyFrame
                {
                    Value = Visibility.Collapsed,
                    KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed))
                });
                framesVisibility.KeyFrames.Add(new DiscreteObjectKeyFrame
                {
                    Value = Visibility.Collapsed,
                    KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(dotSpeed + 0.4))
                });
                Storyboard.SetTarget(framesVisibility, border);
                Storyboard.SetTargetProperty(framesVisibility, new PropertyPath(VisibilityProperty));
                Storyboard.Children.Add(framesVisibility);
            }

            PrivateCanvas.Children.Add(border);
        }

        Storyboard.Begin(PrivateCanvas, isControllable: true);
        if (!IsRunning)
            Storyboard.Pause(PrivateCanvas);
    }

    private Border CreateBorder(int index, double dotInterval, bool needHidden)
    {
        var ellipse = CreateEllipse(index);
        ellipse.HorizontalAlignment = HorizontalAlignment.Center;
        ellipse.VerticalAlignment = VerticalAlignment.Bottom;
        var rt = new RotateTransform { Angle = -dotInterval * index };
        var group = new TransformGroup();
        group.Children.Add(rt);
        var border = new Border
        {
            Width = PrivateCanvas.Width,
            Height = PrivateCanvas.Height,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = group,
            Child = ellipse,
            // 初始可见，避免 NeedHidden 时首帧全灭
            Visibility = Visibility.Visible
        };
        return border;
    }
}
