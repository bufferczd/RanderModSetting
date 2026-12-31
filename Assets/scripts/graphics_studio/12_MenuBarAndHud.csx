using System;
using Sandbox;
using Sandbox.UI;

/// <summary>
/// Registers a "Graphics" quick menu in Sandbox's C-Menu top bar (IMenuBarEvent) for 1-click floating window launch,
/// preset switching, Before/After split compare, A/B original preview, lighting lock, Performance HUD, and full map reset.
/// </summary>
public sealed class BgsMenuBarComponent : Component, IMenuBarEvent
{
	public BgsGraphicsStudioSystem Studio { get; set; }

	void IMenuBarEvent.PopulateMenuBar( IMenuBarEvent.Event e )
	{
		var s = Studio ?? BgsGraphicsStudioSystem.GetCurrent();
		if ( s == null ) return;

		string title = s.IsArabicUi() ? "الرسومات" : "Graphics";
		var menu = e.GetOrAddMenu( title, 150 );

		menu.AddOption( s.IsArabicUi() ? "فتح استوديو الرسومات (F7)" : "Open Graphics Studio (F7)", () =>
		{
			s.FloatingWindowOpen = true;
			s.MarkDirty();
		} );

		menu.AddSeparator();

		// Quick favorite presets right at the top
		foreach ( var favId in s.Config.FavoritePresetIds )
		{
			var entry = s.FindPreset( favId );
			if ( entry == null ) continue;

			string capturedId = entry.Id;
			string label = entry.IsBuiltIn
				? BgsGraphicsStudioSystem.ResolvePhrase( entry.TitleKey, (entry.Profile != null ? entry.Profile.Name : null) ?? capturedId )
				: entry.CustomTitle;

			if ( string.IsNullOrEmpty( label ) )
				label = (entry.Profile != null ? entry.Profile.Name : null) ?? capturedId;

			IMenuBarEvent.Event.AddToggle(
				menu,
				label,
				() => string.Equals( s.ActivePresetId, capturedId, StringComparison.OrdinalIgnoreCase ) && !s.PreviewOriginalMap,
				val =>
				{
					if ( val ) s.ApplyPreset( capturedId, true );
				}
			);
		}

		menu.AddSeparator();

		IMenuBarEvent.Event.AddToggle(
			menu,
			s.IsArabicUi() ? "مقارنة قبل / بعد (Split)" : "Before / After Split Compare",
			() => s.SplitCompareEnabled,
			v => { s.SplitCompareEnabled = v; s.MarkDirty(); }
		);

		IMenuBarEvent.Event.AddToggle(
			menu,
			s.IsArabicUi() ? "معاينة أصل الخريطة (F8)" : "Preview Original Map (F8)",
			() => s.PreviewOriginalMap,
			v => { s.PreviewOriginalMap = v; s.MarkDirty(); }
		);

		IMenuBarEvent.Event.AddToggle(
			menu,
			s.IsArabicUi() ? "إبقاء إضاءة الخريطة الأصلية" : "Keep Map Original Lighting",
			() => s.Config.LockMapLighting,
			v =>
			{
				s.Config.LockMapLighting = v;
				BgsPresetStorage.SaveConfig( s.Config );
				s.MarkDirty();
			}
		);

		IMenuBarEvent.Event.AddToggle(
			menu,
			s.IsArabicUi() ? "عداد الأداء (FPS / ms)" : "Performance HUD (FPS / ms)",
			() => s.Config.ShowPerformanceHud,
			v =>
			{
				s.Config.ShowPerformanceHud = v;
				BgsPresetStorage.SaveConfig( s.Config );
				s.MarkDirty();
			}
		);

		menu.AddSeparator();

		menu.AddOption( s.IsArabicUi() ? "استرجاع افتراضي الخريطة" : "Restore Map Defaults", () =>
		{
			s.RestoreMapDefaults( true );
		} );
	}
}

/// <summary>
/// Attached to Sandbox's active ScreenPanel:
/// 1) Non-interactive Performance Telemetry HUD & Split-Compare labels.
/// 2) Standalone Floating Graphics Studio Window toggled anytime via F7 or C-Menu -> Graphics.
/// </summary>
public sealed class BgsPerformanceHudComponent : PanelComponent
{
	public BgsGraphicsStudioSystem Studio { get; set; }

	private Panel _pill;
	private Label _fpsLabel;
	private Label _msLabel;
	private Label _metaLabel;
	private Panel _splitBadges;
	private Label _leftBadge;
	private Label _rightBadge;

	private Panel _floatingHost;
	private BgsGraphicsStudioPanel _floatingStudio;
	private float _nextTextRefresh;
	private bool _hudBuilt;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		EnsureHudBuilt();
	}

	private void EnsureHudBuilt()
	{
		if ( _hudBuilt || !Panel.IsValid() ) return;
		_hudBuilt = true;

		Panel.AddClass( "bgs-hud-root" );
		Panel.StyleSheet.Load( "/ui/graphics_studio.scss" );

		_pill = Panel.AddChild<Panel>( "bgs-perf-pill" );
		var topRow = _pill.AddChild<Panel>( "bgs-perf-top" );

		_fpsLabel = topRow.AddChild<Label>();
		_fpsLabel.AddClass( "bgs-perf-fps" );

		_msLabel = topRow.AddChild<Label>();
		_msLabel.AddClass( "bgs-perf-ms" );

		_metaLabel = _pill.AddChild<Label>();
		_metaLabel.AddClass( "bgs-perf-meta" );

		_splitBadges = Panel.AddChild<Panel>( "bgs-split-badges" );
		_leftBadge = _splitBadges.AddChild<Label>();
		_leftBadge.AddClass( "bgs-split-tag" );
		_rightBadge = _splitBadges.AddChild<Label>();
		_rightBadge.AddClass( "bgs-split-tag" );
		_rightBadge.AddClass( "right" );

		// Standalone floating studio window container (hidden until F7 or C-menu launch)
		_floatingHost = Panel.AddChild<Panel>( "bgs-floating-window" );
		_floatingHost.AddClass( "hidden" );
		try
		{
			_floatingStudio = new BgsGraphicsStudioPanel();
			_floatingStudio.OnRequestClose = () =>
			{
				var s = Studio ?? BgsGraphicsStudioSystem.GetCurrent();
				if ( s != null )
				{
					s.FloatingWindowOpen = false;
					s.MarkDirty();
				}
			};
			_floatingStudio.Parent = _floatingHost;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to create floating studio UI: {ex.Message}" );
		}
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		EnsureHudBuilt();

		var s = Studio ?? BgsGraphicsStudioSystem.GetCurrent();
		if ( s == null || !_pill.IsValid() ) return;

		bool windowOpen = s.FloatingWindowOpen;
		if ( _floatingHost.IsValid() )
		{
			_floatingHost.SetClass( "hidden", !windowOpen );
			Panel.SetClass( "window-open", windowOpen );
		}

		bool showHud = s.Config.ShowPerformanceHud || s.ActiveProfile.ShowPerformanceHud;
		_pill.SetClass( "hidden", !showHud );
		_splitBadges.SetClass( "hidden", !s.SplitCompareEnabled || s.PreviewOriginalMap );

		if ( Time.Now < _nextTextRefresh ) return;
		_nextTextRefresh = Time.Now + 0.12f;

		if ( showHud )
		{
			_fpsLabel.Text = $"{s.AvgFps:0} FPS";
			_msLabel.Text = $"{s.CurrentFrameMs:0.0} ms";

			var entry = s.FindPreset( s.ActivePresetId );
			string presetName = entry != null
				? (entry.IsBuiltIn ? BgsGraphicsStudioSystem.ResolvePhrase( entry.TitleKey, (entry.Profile != null ? entry.Profile.Name : null) ) : entry.CustomTitle)
				: s.ActiveProfile.Name;
			if ( string.IsNullOrEmpty( presetName ) )
				presetName = s.ActiveProfile.Name;

			string dbg = s.ActiveProfile.OverrideCamera && s.ActiveProfile.DebugMode != SceneCameraDebugMode.Normal
				? $" • {s.ActiveProfile.DebugMode}"
				: "";

			_metaLabel.Text = $"{presetName}  •  {s.ActivePassCount} passes{dbg}";
		}

		if ( s.SplitCompareEnabled && !s.PreviewOriginalMap )
		{
			_leftBadge.Text = s.IsArabicUi() ? "قبل (الأصل)" : "BEFORE";
			_rightBadge.Text = s.IsArabicUi() ? "بعد (المعدّل)" : "AFTER";
		}
	}
}
