using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class LiveBlurRenderFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingSkybox;
        [Range(1, 4)] public int downsample = 2; // Çözünürlüğü düşürerek devasa performans ve doğal yumuşaklık verir
        [Range(1, 5)] public int iterations = 3;  // Blur kalitesi/tekrarı
        [Range(0.5f, 4f)] public float blurSize = 1.5f;
        public Shader blurShader;
    }

    public Settings settings = new Settings();

    class BlurPass : ScriptableRenderPass
    {
        private Settings _settings;
        private Material _blurMat;
        private RTHandle _sourceHandle;
        private RTHandle _rt1;
        private RTHandle _rt2;

        private static readonly int OffsetsID = Shader.PropertyToID("_Offsets");
        private static readonly int GlobalBlurTexID = Shader.PropertyToID("_LiveBlurTex");

        public BlurPass(Settings settings)
        {
            _settings = settings;
            renderPassEvent = settings.renderPassEvent;
            if (settings.blurShader != null)
            {
                _blurMat = CoreUtils.CreateEngineMaterial(settings.blurShader);
            }
        }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            RenderTextureDescriptor desc = renderingData.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;
            desc.width = Mathf.Max(1, desc.width >> _settings.downsample);
            desc.height = Mathf.Max(1, desc.height >> _settings.downsample);

            RenderingUtils.ReAllocateIfNeeded(ref _rt1, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_BlurRT1");
            RenderingUtils.ReAllocateIfNeeded(ref _rt2, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_BlurRT2");
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (_blurMat == null) return;

            CommandBuffer cmd = CommandBufferPool.Get("LiveBackgroundBlur");
            _sourceHandle = renderingData.cameraData.renderer.cameraColorTargetHandle;

            // Ekran görüntüsünü küçük buffer'a al
            Blitter.BlitCameraTexture(cmd, _sourceHandle, _rt1);

            // Kawase Blur döngüsü
            RTHandle currentSource = _rt1;
            RTHandle currentDest = _rt2;

            for (int i = 0; i < _settings.iterations; i++)
            {
                float offset = (i * _settings.blurSize) + 1.0f;
                _blurMat.SetVector(OffsetsID, new Vector4(offset / currentSource.rt.width, offset / currentSource.rt.height, 0, 0));

                Blitter.BlitCameraTexture(cmd, currentSource, currentDest, _blurMat, 0);

                // Ping-pong takası
                RTHandle temp = currentSource;
                currentSource = currentDest;
                currentDest = temp;
            }

            // Oluşan canlı blurlu dokuyu tüm shader'ların okuyabileceği global değişkene yaz
            cmd.SetGlobalTexture(GlobalBlurTexID, currentSource);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        public void Cleanup()
        {
            CoreUtils.Destroy(_blurMat);
            _rt1?.Release();
            _rt2?.Release();
        }
    }

    private BlurPass _blurPass;

    public override void Create()
    {
        if (settings.blurShader == null)
            settings.blurShader = Shader.Find("Hidden/FastKawaseBlurURP");

        _blurPass = new BlurPass(settings);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // Yalnızca oyun kamerasında çalıştır (Sahne/Preview pencerelerini yorma)
        if (renderingData.cameraData.cameraType == CameraType.Game)
        {
            renderer.EnqueuePass(_blurPass);
        }
    }

    protected override void Dispose(bool disposing)
    {
        _blurPass?.Cleanup();
    }
}