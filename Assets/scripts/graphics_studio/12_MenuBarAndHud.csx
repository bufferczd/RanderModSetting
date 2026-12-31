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
	private Panel _bodycamOsd;
	private Panel _bodycamRecDot;
	private Label _bodycamTimeLbl;
	private Label _bodycamModelLbl;
	private Label _bodycamMetaLbl;
	private bool _dateTimeBlocked;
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

		// Authentic Axon-style Bodycam REC / Timestamp Overlay (non-interactive)
		_bodycamOsd = Panel.AddChild<Panel>( "bgs-bodycam-osd" );
		_bodycamOsd.AddClass( "hidden" );
		var bcTop = _bodycamOsd.AddChild<Panel>( "bgs-bc-row" );
		_bodycamRecDot = bcTop.AddChild<Panel>( "bgs-bc-dot" );
		var bcRecLbl = bcTop.AddChild<Label>();
		bcRecLbl.AddClass( "bgs-bc-rec" );
		bcRecLbl.Text = "REC";
		_bodycamTimeLbl = bcTop.AddChild<Label>();
		_bodycamTimeLbl.AddClass( "bgs-bc-time" );
		_bodycamModelLbl = _bodycamOsd.AddChild<Label>();
		_bodycamModelLbl.AddClass( "bgs-bc-model" );
		_bodycamModelLbl.Text = "AXON BODY 4   X6039B41K";
		_bodycamMetaLbl = _bodycamOsd.AddChild<Label>();
		_bodycamMetaLbl.AddClass( "bgs-bc-meta" );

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
					s.EndHoverPreview();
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

		var eff = s.EffectiveProfile;
		bool photoActive = BgsGraphicsStudioSystem.IsPhotoModeActive( Scene );
		bool showBodycam = !photoActive && !s.PreviewOriginalMap && eff != null && eff.BodycamShaderEnabled && eff.BodycamHudOverlay && eff.BodycamStrength > 0.05f;
		bool showHud = s.Config.ShowPerformanceHud;
		_pill.SetClass( "hidden", !showHud );
		_pill.SetClass( "bodycam-shift", showBodycam );
		_splitBadges.SetClass( "hidden", true );
		if ( _bodycamOsd.IsValid() ) _bodycamOsd.SetClass( "hidden", !showBodycam );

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

		if ( showBodycam && _bodycamTimeLbl.IsValid() )
		{
			bool blink = (((int)(Time.Now * 2.0f)) & 1) == 0;
			if ( _bodycamRecDot.IsValid() ) _bodycamRecDot.SetClass( "dim", !blink );
			_bodycamTimeLbl.Text = GetBodycamTimestamp();
			if ( _bodycamMetaLbl.IsValid() )
				_bodycamMetaLbl.Text = $"1080P  {s.AvgFps:0}FPS  WIDE  CAM-01";
		}
	}

	private string GetBodycamTimestamp()
	{
		if ( !_dateTimeBlocked )
		{
			try
			{
				return ReadSystemClockCore();
			}
			catch ( Exception )
			{
				_dateTimeBlocked = true;
			}
		}
		int totalSec = (int)MathF.Floor( (float)(Time.NowDouble % 86400.0) );
		if ( totalSec < 0 ) totalSec = 0;
		int hh = totalSec / 3600;
		int mm = (totalSec / 60) % 60;
		int ss = totalSec % 60;
		return $"REC {hh:00}:{mm:00}:{ss:00}";
	}

	private string ReadSystemClockCore()
	{
		return DateTime.Now.ToString( "yyyy-MM-dd  HH:mm:ss" );
	}
}
