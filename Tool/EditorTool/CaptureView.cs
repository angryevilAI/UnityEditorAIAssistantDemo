using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditorAIAssistant.Tools
{
    /// <summary>
    /// 截取编辑器画面的工具：把 Game 视图 / Scene 视图 / 指定相机的画面作为图片交给模型。
    /// 需要用户开启「支持图片输入」，否则直接返回失败——不这样的话图片会在发送前被静默剥离，
    /// 模型只收到文字，调用方完全无感。
    /// </summary>
    public partial class EditorTool
    {
        /// <summary>截图长边上限，防止把超大分辨率画面塞给模型。</summary>
        private const int MaxCaptureSize = 2048;

        /// <summary>等待相机渲染的超时时间（毫秒）。</summary>
        private const int CaptureRenderTimeoutMs = 1500;

        public async Task<object> CaptureView(string args)
        {
            if (_toolEnvironment == null || !_toolEnvironment.Config.EnableImageInput)
                return Utility.Fail("当前未开启“支持图片输入”，无法把画面交给模型。请在 API 设置中开启后重试。");

            string source = "game";
            string cameraName = null;
            int maxSize = 1024;
            string detail = "high";

            try
            {
                if (!string.IsNullOrEmpty(args) && args != "{}")
                {
                    JObject argsJson = JObject.Parse(args);
                    if (argsJson["source"] != null) source = argsJson.Value<string>("source").Trim().ToLowerInvariant();
                    if (argsJson["camera"] != null) cameraName = argsJson.Value<string>("camera");
                    if (argsJson["max_size"] != null) maxSize = Mathf.Clamp(argsJson.Value<int>("max_size"), 64, MaxCaptureSize);
                    if (argsJson["detail"] != null) detail = argsJson.Value<string>("detail");
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"参数解析失败: {e.Message}");
            }

            try
            {
                byte[] png = null;
                string description = null;

                if (source == "scene")
                {
                    SceneView sceneView = SceneView.lastActiveSceneView;
                    if (sceneView == null || sceneView.camera == null)
                        return Utility.Fail("没有打开的 Scene 视图，无法截取场景画面。");

                    var captured = await CaptureFromCamera(sceneView.camera, maxSize);
                    png = captured.png;
                    description = captured.refreshed
                        ? "已截取 Scene 视图"
                        : "已截取 Scene 视图（警告：未等到本帧渲染，画面可能是旧帧或黑图，请让 Scene 视图保持可见后重试）";
                }
                else if (source == "camera")
                {
                    Camera camera = FindCamera(cameraName);
                    if (camera == null)
                        return Utility.Fail($"找不到相机：{cameraName ?? "MainCamera"}");

                    var captured = await CaptureFromCamera(camera, maxSize);
                    png = captured.png;
                    description = captured.refreshed
                        ? $"已截取相机 [{camera.name}] 的画面"
                        : $"已截取相机 [{camera.name}]（警告：未等到本帧渲染，画面可能是旧帧或黑图）";
                }
                else
                {
                    var captured = await CaptureGameView(maxSize);
                    png = captured.png;
                    description = captured.description;
                }

                if (png == null || png.Length == 0)
                    return Utility.Fail("截图失败：没有得到画面数据。");

                return Utility.SuccessWithImages($"{description}（{png.Length / 1024}KB）", new[] { Utility.ToDataUrl(png, "image/png") }, detail);
            }
            catch (Exception e)
            {
                return Utility.Fail($"截图时发生错误: {e.Message}");
            }
        }

        /// <summary>
        /// 截取 Game 视图。
        /// 播放模式下用引擎级捕获（含 Overlay UI，和玩家看到的完全一致）；
        /// 编辑模式下 CaptureScreenshotAsTexture 拿不到数据（实测返回 null），
        /// 退回用主相机 + 镜像相机渲染，此时不包含 Screen Space - Overlay 的 UI，会在描述里注明。
        /// </summary>
        private static async Task<(byte[] png, string description)> CaptureGameView(int maxSize)
        {
            if (Application.isPlaying)
            {
                Texture2D screen = null;
                Texture2D scaled = null;
                try
                {
                    screen = ScreenCapture.CaptureScreenshotAsTexture();
                    if (screen != null)
                    {
                        scaled = Downscale(screen, maxSize);
                        return (scaled.EncodeToPNG(), $"已截取 Game 视图 {screen.width}x{screen.height}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[CaptureView] Game 视图捕获失败，改用主相机渲染: {e.Message}");
                }
                finally
                {
                    if (scaled != null && scaled != screen) UnityEngine.Object.DestroyImmediate(scaled);
                    if (screen != null) UnityEngine.Object.DestroyImmediate(screen);
                }
            }

            // 编辑模式（或上面捕获失败）：退回用主相机渲染
            Camera camera = FindCamera(null);
            if (camera == null)
                return (null, "没有找到可用的相机（MainCamera 或任何启用的相机），无法截取 Game 视图。需要看场景的话请改用 source=scene。");

            var captured = await CaptureFromCamera(camera, maxSize);
            string description = captured.refreshed
                ? $"已截取 Game 视图（由相机 [{camera.name}] 渲染；编辑模式下不含 Overlay UI，需要完整画面请进入 Play 模式）"
                : $"已截取 Game 视图（相机 [{camera.name}]；警告：未等到本帧渲染，画面可能是旧帧或黑图）";
            return (captured.png, description);
        }

        /// <summary>
        /// 用一台临时相机（复制目标相机参数）渲染到 RenderTexture，等这一帧真的渲染完再读像素。
        /// 不能直接用 Camera.Render()：它在 SRP（URP/HDRP）下不生效。
        /// </summary>
        private static async Task<(byte[] png, bool refreshed)> CaptureFromCamera(Camera sourceCamera, int maxSize)
        {
            if (sourceCamera == null) return (null, false);

            int width = sourceCamera.pixelWidth;
            int height = sourceCamera.pixelHeight;
            // Scene 视图相机等在极端情况下可能报 0，兜个底
            if (width <= 1 || height <= 1)
            {
                width = 1280;
                height = 720;
            }

            float scale = Mathf.Min(1f, (float)maxSize / Mathf.Max(width, height));
            width = Mathf.Max(1, Mathf.RoundToInt(width * scale));
            height = Mathf.Max(1, Mathf.RoundToInt(height * scale));

            GameObject mirrorObject = null;
            RenderTexture renderTexture = null;
            Camera mirror = null;

            try
            {
                mirrorObject = new GameObject("AIAssistantCaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
                mirror = mirrorObject.AddComponent<Camera>();
                mirror.CopyFrom(sourceCamera);
                // CopyFrom 只复制相机“设置”，不会带上 Transform。机位必须单独同步，
                // 否则镜像相机停在原点、朝向默认，截出来的不是目标相机看到的画面。
                mirror.transform.SetPositionAndRotation(sourceCamera.transform.position, sourceCamera.transform.rotation);
                mirror.enabled = true;

                renderTexture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                mirror.targetTexture = renderTexture;

                // 强制编辑器重绘：编辑器空闲时可能根本没有渲染帧，光等是等不到的
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                bool refreshed = await WaitForCameraRender(mirror);

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = renderTexture;
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    texture.Apply();
                    return (texture.EncodeToPNG(), refreshed);
                }
                finally
                {
                    RenderTexture.active = previous;
                    UnityEngine.Object.DestroyImmediate(texture);
                }
            }
            finally
            {
                if (mirror != null)
                {
                    // 立刻停用，避免它在后续帧继续渲染
                    mirror.enabled = false;
                    mirror.targetTexture = null;
                }
                DeferCleanup(mirrorObject, renderTexture);
            }
        }

        /// <summary>
        /// 把清理推迟到本帧结束后执行。
        /// 原因：RenderPipelineManager.endCameraRendering 是在管线遍历相机列表的过程中触发的，
        /// 此时立刻销毁镜像相机，URP 会在同一帧稍后（如 EndContextRendering、PhysicsWorldRenderer）
        /// 访问到已销毁的 Camera，抛 MissingReferenceException。
        /// RenderTexture 也一并延迟释放，等到这时才真的没人再用它。
        /// </summary>
        private static void DeferCleanup(GameObject mirrorObject, RenderTexture renderTexture)
        {
            EditorApplication.delayCall += () =>
            {
                if (renderTexture != null) RenderTexture.ReleaseTemporary(renderTexture);
                if (mirrorObject != null) UnityEngine.Object.DestroyImmediate(mirrorObject);
            };
        }

        /// <summary>
        /// 等待指定相机完成一次渲染：URP 走 RenderPipelineManager.endCameraRendering，内置管线走 Camera.onPostRender，
        /// 两个都挂上、超时就放弃（避免编辑器不重绘时把整条工具链挂死）。
        /// </summary>
        private static async Task<bool> WaitForCameraRender(Camera camera)
        {
            TaskCompletionSource<bool> completion = new();

            Action<ScriptableRenderContext, Camera> srpHandler = (context, renderedCamera) =>
            {
                if (renderedCamera == camera) completion.TrySetResult(true);
            };
            // 内置管线走 Camera.onPostRender，它的委托类型是 Camera.CameraCallback（与 Action<Camera> 不通用）
            Camera.CameraCallback builtinHandler = renderedCamera =>
            {
                if (renderedCamera == camera) completion.TrySetResult(true);
            };

            RenderPipelineManager.endCameraRendering += srpHandler;
            Camera.onPostRender += builtinHandler;
            try
            {
                Task completedTask = await Task.WhenAny(completion.Task, Task.Delay(CaptureRenderTimeoutMs));
                return completedTask == completion.Task;
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= srpHandler;
                Camera.onPostRender -= builtinHandler;
            }
        }

        /// <summary>
        /// 把纹理等比缩到长边不超过 maxSize；本来就够小则原样返回（注意此时调用方不能重复销毁）。
        /// </summary>
        private static Texture2D Downscale(Texture2D source, int maxSize)
        {
            int longest = Mathf.Max(source.width, source.height);
            if (longest <= maxSize) return source;

            float scale = (float)maxSize / longest;
            int width = Mathf.Max(1, Mathf.RoundToInt(source.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(source.height * scale));

            RenderTexture renderTexture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, renderTexture);
                RenderTexture.active = renderTexture;

                Texture2D result = new Texture2D(width, height, TextureFormat.RGB24, false);
                result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                result.Apply();
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }

        /// <summary>
        /// 按名字找相机；没给名字时优先 Tag=MainCamera，其次场景里第一台启用的相机。
        /// </summary>
        private static Camera FindCamera(string cameraName)
        {
            Camera[] cameras = Camera.allCameras;

            if (!string.IsNullOrEmpty(cameraName))
            {
                foreach (Camera camera in cameras)
                {
                    if (camera.name == cameraName) return camera;
                }
                return null;
            }

            if (Camera.main != null) return Camera.main;

            foreach (Camera camera in cameras)
            {
                if (camera.isActiveAndEnabled) return camera;
            }
            return null;
        }
    }
}
