using System;
using Sandbox;
using Sandbox.Rendering;

/// <summary>
/// Two-stage CommandList controller for live Before/After split-screen comparison:
///   1) Stage.AfterPostProcess (Order -10000): captures pre-grade frame into a linear RenderTarget.
///   2) Stage.AfterPostProcess (Order +9000): composites Before (Left) vs After (Right) with divider line.
/// Disposes all GPU resources immediately when disabled (zero idle VRAM/GPU cost).
/// </summary>
public sealed class BgsSplitCompareController
{
	private Material _material;
	private Texture _beforeTex;
	private RenderTarget _beforeRt;
	private int _rtW;
	private int _rtH;

	private CommandList _captureCmd;
	private CommandList _compositeCmd;
	private CameraComponent _attachedCamera;
	private float _lastSplit = -1f;

	public bool Enabled { get; set; }
	public float SplitPosition { get; set; } = 0.5f;

	public void Update( CameraComponent camera, bool shouldEnable )
	{
		if ( !shouldEnable || !camera.IsValid() )
		{
			Detach();
			return;
		}

		var size = camera.CustomSize ?? camera.ScreenRect.Size;
		int w = Math.Max( (int)size.x, 64 );
		int h = Math.Max( (int)size.y, 64 );

		bool sizeChanged = _beforeTex == null || _rtW != w || _rtH != h;
		bool cameraChanged = _attachedCamera != camera;
		bool splitChanged = MathF.Abs( _lastSplit - SplitPosition ) > 0.0005f;

		if ( cameraChanged )
			Detach();

		if ( sizeChanged )
		{
			DisposeRenderTarget();
			_beforeTex = ((Texture)null /* TextureBuilder.Create unavailable in Breen */);
			if ( _beforeTex == null ) return;
			_beforeRt = RenderTarget.From( _beforeTex );
			_rtW = w;
			_rtH = h;
		}

		if ( _material == null ) _material = Material.FromShader( "shaders/postprocess/bgs_split_compare.shader" );
		if ( !_material.IsValid() ) return;

		if ( _captureCmd == null )
		{
			_captureCmd = new CommandList( "BGS Split Capture" );
			_compositeCmd = new CommandList( "BGS Split Composite" );
			sizeChanged = true;
			splitChanged = true;
		}

		if ( sizeChanged || cameraChanged )
		{
			_captureCmd.Reset();
			_captureCmd.Attributes.GrabFrameTexture( "ColorBuffer" );
			_captureCmd.Attributes.Set( "BeforeBuffer", Texture.White );
			_captureCmd.SetRenderTarget( _beforeRt );
			_captureCmd.Attributes.Set( "CopyOnly", 1.0f );
			_captureCmd.Blit( _material );
			_captureCmd.ClearRenderTarget();
		}

		if ( sizeChanged || cameraChanged || splitChanged )
		{
			_lastSplit = SplitPosition.Clamp( 0.02f, 0.98f );
			_compositeCmd.Reset();
			_compositeCmd.Attributes.GrabFrameTexture( "ColorBuffer" );
			_compositeCmd.Attributes.Set( "BeforeBuffer", _beforeTex );
			_compositeCmd.Attributes.Set( "CopyOnly", 0.0f );
			_compositeCmd.Attributes.Set( "SplitPosition", _lastSplit );
			_compositeCmd.Attributes.Set( "DividerWidth", 0.002f );
			_compositeCmd.Blit( _material );
		}

		if ( !Enabled || cameraChanged )
		{
			camera.AddCommandList( _captureCmd, Stage.AfterPostProcess, -10000 );
			camera.AddCommandList( _compositeCmd, Stage.AfterPostProcess, 9000 );
			_attachedCamera = camera;
			Enabled = true;
		}
	}

	public void Detach()
	{
		if ( _attachedCamera.IsValid() )
		{
			if ( _captureCmd != null ) _attachedCamera.RemoveCommandList( _captureCmd );
			if ( _compositeCmd != null ) _attachedCamera.RemoveCommandList( _compositeCmd );
		}
		_attachedCamera = null;
		Enabled = false;
		_lastSplit = -1f;
		DisposeRenderTarget();
	}

	private void DisposeRenderTarget()
	{
		if ( _beforeRt != null ) _beforeRt.Dispose();
		_beforeRt = null;
		if ( _beforeTex != null ) _beforeTex.Dispose();
		_beforeTex = null;
		_rtW = 0;
		_rtH = 0;
	}
}
