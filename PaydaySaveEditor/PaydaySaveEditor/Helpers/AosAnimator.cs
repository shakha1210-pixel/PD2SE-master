using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PD2.Helpers
{
	public static class AosAnimator
	{
		private static readonly CubicEase EaseOut = new() { EasingMode = EasingMode.EaseOut };

		public static void AnimateIn(UIElement element, int delayMs = 0, double offsetY = 16, int durationMs = 360)
		{
			if (element == null) return;

			if (element.RenderTransform is not TranslateTransform tt)
			{
				tt = new TranslateTransform();
				element.RenderTransform = tt;
			}

			element.Opacity = 0;
			tt.Y = offsetY;

			var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(durationMs))
			{
				BeginTime = TimeSpan.FromMilliseconds(delayMs),
				EasingFunction = EaseOut
			};

			var slide = new DoubleAnimation(offsetY, 0, TimeSpan.FromMilliseconds(durationMs))
			{
				BeginTime = TimeSpan.FromMilliseconds(delayMs),
				EasingFunction = EaseOut
			};

			element.BeginAnimation(UIElement.OpacityProperty, fade);
			tt.BeginAnimation(TranslateTransform.YProperty, slide);
		}

		public static void StaggerPanel(Panel panel, int stepDelayMs = 45, double offsetY = 14)
		{
			if (panel == null) return;
			int index = 0;
			foreach (UIElement child in panel.Children)
			{
				if (child.Visibility == Visibility.Visible)
				{
					AnimateIn(child, Math.Min(index * stepDelayMs, 270), offsetY);
					index++;
				}
			}
		}

		public static void PulseFade(UIElement element, int durationMs = 260)
		{
			if (element == null) return;
			var anim = new DoubleAnimation(0.55, 1.0, TimeSpan.FromMilliseconds(durationMs))
			{
				EasingFunction = EaseOut
			};
			element.BeginAnimation(UIElement.OpacityProperty, anim);
		}
	}
}
