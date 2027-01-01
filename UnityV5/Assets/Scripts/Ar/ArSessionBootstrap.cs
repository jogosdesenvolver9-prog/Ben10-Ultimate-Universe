using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace OmnitrixV5.Ar
{
    public sealed class ArSessionBootstrap : MonoBehaviour
    {
        [SerializeField] private ARSession session;
        [SerializeField] private float startupTimeoutSeconds = 20f;
        public event Action<string, bool> StatusChanged;

        private bool _started;

        private IEnumerator Start()
        {
            if (_started) yield break;
            _started = true;
            StatusChanged?.Invoke("Preparando câmera e serviço ARCore…", false);

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Permission.RequestUserPermission(Permission.Camera);
                float permissionWait = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.Camera) && permissionWait < 12f)
                {
                    permissionWait += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                {
                    StatusChanged?.Invoke("A permissão da câmera foi negada. Autorize nas configurações do Android e tente novamente.", true);
                    yield break;
                }
            }
#endif

            if (session == null) session = FindFirstObjectByType<ARSession>();
            if (session == null)
            {
                StatusChanged?.Invoke("AR Session não foi configurada nesta cena.", true);
                yield break;
            }

            yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.Unsupported)
            {
                StatusChanged?.Invoke("Este dispositivo não é compatível com ARCore. A câmera AR não pode ser iniciada.", true);
                yield break;
            }

            yield return ARSession.Install();
            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                StatusChanged?.Invoke("O Google Play Services for AR precisa ser instalado ou atualizado.", true);
                yield break;
            }

            session.enabled = true;
            float elapsed = 0f;
            while (ARSession.state != ARSessionState.SessionTracking && elapsed < startupTimeoutSeconds)
            {
                if (ARSession.state == ARSessionState.Unsupported || ARSession.state == ARSessionState.None)
                {
                    StatusChanged?.Invoke("O serviço AR não conseguiu iniciar. Verifique compatibilidade, câmera e Google Play Services for AR.", true);
                    yield break;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (ARSession.state == ARSessionState.SessionTracking)
                StatusChanged?.Invoke("Câmera AR ativa. Procure sua mão no enquadramento.", false);
            else
                StatusChanged?.Invoke("A inicialização AR excedeu o tempo limite. Verifique as permissões e tente novamente.", true);
        }

        public void Retry()
        {
            _started = false;
            if (session != null) session.enabled = false;
            StartCoroutine(Start());
        }
    }
}
