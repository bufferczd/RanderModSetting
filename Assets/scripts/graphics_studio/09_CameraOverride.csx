using System;
using Sandbox;

/// <summary>
/// Applies user FOV, clip planes, AA/post-process toggles, Raycast DoF Auto-Focus,
/// and cheat/singleplayer-guarded Borealis debug visualization modes on Scene.Camera
/// inside OnPreRender. Automatically yields while Sandbox's Photo Mode is active.
/// </summary>
public sealed class BgsCameraOverride : Component
{
	public BgsGraphicsStudioSystem Studio { get; set; }

	private float _smoothedFocusDistance = 220f;
	private bool _cameraWasOverridden;

	/// <summary>
	/// Developer debug render modes (Wireframe, FullBright, Overdraw, etc.) are permitted
	/// in singleplayer / solo host sessions or whenever sv_cheats is active.
	/// </summary>
	public static bool CanUseDebugModes()
	{
		if ( Game.CheatsEnabled ) return true;
		if ( !Networking.IsActive ) return true;
		return Networking.IsHost && Connection.All.Count <= 1;
	}

	protected override void OnPreRender()
	{
		var camera = (Scene != null ? Scene.Camera : null);
		if ( Studio == null || !camera.IsValid() ) return;

		// Respect Sandbox's built-in Photo Mode without referencing its internal PhotoModeSystem type
		if ( BgsGraphicsStudioSystem.IsPhotoModeActive( Scene ) )
			return;

		var p = Studio.EffectiveProfile;
		if ( p == null || Studio.PreviewOriginalMap )
		{
			if ( _cameraWasOverridden )
			{
				Studio.Snapshot.RestoreCamera();
				_cameraWasOverridden = false;
			}
			return;
		}

		Studio.Snapshot.CaptureCamera( camera );

		if ( p.OverrideCamera )
		{
			if ( p.OverrideFov )
			{
				camera.FovAxis = CameraComponent.Axis.Vertical;
				camera.FieldOfView = Screen.CreateVerticalFieldOfView( p.FieldOfView.Clamp( 30f, 150f ), 9.0f / 16.0f );
			}

			if ( p.OverrideClipPlanes )
			{
				camera.ZNear = p.ZNear.Clamp( 1f, 500f );
				camera.ZFar = p.ZFar.Clamp( 500f, 100000f );
			}
			else if ( Studio.Snapshot.Camera != null )
			{
				camera.ZNear = Studio.Snapshot.Camera.ZNear;
				camera.ZFar = Studio.Snapshot.Camera.ZFar;
			}
			camera.EnablePostProcessing = p.EnablePostProcessing;
			// EnablePostProcessVolumes is not exposed on CameraComponent in Breen
			camera.DisableAntiAliasing = p.DisableAntiAliasing;

			if ( p.OverrideBackgroundColor )
				camera.BackgroundColor = p.CameraBackgroundColor.ToColor();
			else if ( Studio.Snapshot.Camera != null )
				camera.BackgroundColor = Studio.Snapshot.Camera.BackgroundColor;

			if ( CanUseDebugModes() )
			{
				camera.DebugMode = p.DebugMode;
				camera.WireframeMode = p.WireframeMode;
			}
			else
			{
				camera.DebugMode = SceneCameraDebugMode.Normal;
				camera.WireframeMode = false;
			}

			_cameraWasOverridden = true;
		}
		else if ( _cameraWasOverridden )
		{
			Studio.Snapshot.RestoreCamera();
			_cameraWasOverridden = false;
		}

		// Smart Raycast Auto-Focus for Depth of Field
		if ( p.OverrideDepthOfField && p.DofAutoFocus && Studio.DofComponent.IsValid() )
		{
			var origin = camera.WorldPosition;
			var forward = camera.WorldRotation.Forward;
			var tr = Scene.Trace.Ray( origin, origin + forward * 16000f )
				.WithoutTags( "player", "trigger" )
				.Run();

			float targetDist = tr.Hit ? tr.Distance.Clamp( 12f, 16000f ) : 2000f;
			float speed = p.DofAutoFocusSpeed.Clamp( 0.5f, 30f );
			float factor = 1f - MathF.Exp( -speed * MathF.Max( Time.Delta, 0.001f ) );
			_smoothedFocusDistance = _smoothedFocusDistance + (targetDist - _smoothedFocusDistance) * factor;
			Studio.DofComponent.FocalDistance = _smoothedFocusDistance;
		}
	}
}
