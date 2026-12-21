using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace WSTO.Net
{
    /// <summary>
    /// Thin HTTPS client for the existing WHSTO API (Fastify). Only uses documented routes:
    /// GET /health, POST /auth/login, POST /auth/refresh, GET /auth/me.
    /// No secrets are stored in the build; tokens come from the user's own login.
    /// </summary>
    public class WhstoApiClient
    {
        public string BaseUrl { get; }
        public bool Configured => !string.IsNullOrEmpty(BaseUrl);
        public string AccessToken { get; private set; }
        string refreshToken;

        public WhstoApiClient(string baseUrl)
        {
            BaseUrl = string.IsNullOrEmpty(baseUrl) ? "" : baseUrl.TrimEnd('/');
            if (Configured && !BaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning("[WSTO] API base URL must use HTTPS; ignoring " + BaseUrl);
                BaseUrl = "";
            }
        }

        [Serializable] public class HealthResponse { public bool ok; public string service; public string time; }
        [Serializable] class LoginBody { public string identifier; public string password; public string deviceName; }
        [Serializable] class RefreshBody { public string refreshToken; }
        [Serializable] public class PublicUser { public string id; public string username; public string displayName; }
        [Serializable] public class LoginResponse { public PublicUser user; public string accessToken; public string refreshToken; public bool mfaRequired; }

        public IEnumerator Health(Action<bool, string> done)
        {
            if (!Configured) { done(false, "not_configured"); yield break; }
            using (var req = UnityWebRequest.Get(BaseUrl + "/health"))
            {
                req.timeout = 20; // free Render instances can take a while to wake up
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { done(false, req.error); yield break; }
                HealthResponse h = null;
                try { h = JsonUtility.FromJson<HealthResponse>(req.downloadHandler.text); } catch { }
                done(h != null && h.ok, h?.service ?? "");
            }
        }

        public IEnumerator Login(string identifier, string password, Action<LoginResponse, string> done)
        {
            if (!Configured) { done(null, "not_configured"); yield break; }
            var body = JsonUtility.ToJson(new LoginBody { identifier = identifier, password = password, deviceName = "WSTO Crazy Bird Party" });
            using (var req = Post("/auth/login", body))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { done(null, req.responseCode == 401 ? "invalid_credentials" : req.error); yield break; }
                var r = JsonUtility.FromJson<LoginResponse>(req.downloadHandler.text);
                if (r != null && !r.mfaRequired) { AccessToken = r.accessToken; refreshToken = r.refreshToken; }
                done(r, r != null && r.mfaRequired ? "mfa_required" : null);
            }
        }

        public IEnumerator Refresh(Action<bool> done)
        {
            if (!Configured || string.IsNullOrEmpty(refreshToken)) { done(false); yield break; }
            using (var req = Post("/auth/refresh", JsonUtility.ToJson(new RefreshBody { refreshToken = refreshToken })))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { done(false); yield break; }
                var r = JsonUtility.FromJson<LoginResponse>(req.downloadHandler.text);
                if (r != null && !string.IsNullOrEmpty(r.accessToken)) { AccessToken = r.accessToken; if (!string.IsNullOrEmpty(r.refreshToken)) refreshToken = r.refreshToken; done(true); }
                else done(false);
            }
        }

        public void Logout() { AccessToken = null; refreshToken = null; }

        UnityWebRequest Post(string path, string json)
        {
            var req = new UnityWebRequest(BaseUrl + path, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 20,
            };
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(AccessToken)) req.SetRequestHeader("Authorization", "Bearer " + AccessToken);
            return req;
        }
    }
}
