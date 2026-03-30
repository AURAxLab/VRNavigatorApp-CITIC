/*
 * -----------------------------------------------------------------------------
 * Project: VR Navigator - CITIC/ECCI
 * Author: Alexander Barquero Elizondo, Ph.D.
 * Laboratory: AURAxLab
 * Institution: CITIC/ECCI, Universidad de Costa Rica
 * License: MIT
 * -----------------------------------------------------------------------------
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace VRNavigator.Core
{
    /// <summary>
    /// Agente virtual conversacional con LLM para la sala final del CITIC.
    /// Permite a los visitantes hacer preguntas sobre la ECCI, el CITIC,
    /// las líneas de investigación, la oferta académica, etc.
    ///
    /// Arquitectura actual (standalone):
    ///   Micrófono Quest 3 → STT API → LLM API → TTS API → AudioSource
    ///
    /// Arquitectura futura (con OVARP):
    ///   Micrófono Quest 3 → ZMQ (TCP 5555/5556) → OVARP Server → STT+LLM+TTS
    ///   El OVARP Server maneja proveedores (OpenAI/Gemini/Ollama/custom),
    ///   perfiles de agente, sesiones de experimento, y telemetría.
    ///   Ver: OpenVirtualAgentFramework-Server para integración ZMQ.
    ///   Cuando se integre OVARP, reemplazar CallLLM/TranscribeAudio/SpeakText
    ///   con el cliente ZMQ que envía audio crudo y recibe audio TTS + acciones.
    ///
    /// Soporta múltiples backends (standalone):
    /// - OpenAI GPT-4o (Realtime API o Chat Completions)
    /// - Anthropic Claude
    /// - Servidor local (Ollama, LM Studio)
    /// - whisper.unity para STT local
    /// </summary>
    public class VirtualAgentController : MonoBehaviour
    {
        [Header("Configuración del Agente")]
        [SerializeField] private string agentName = "Agente CITIC";
        [TextArea(8, 20)]
        [SerializeField] private string systemPrompt = @"Sos un agente virtual del Centro de Investigaciones en Tecnologías de la Información y Comunicación (CITIC) de la Universidad de Costa Rica.

Tu rol es ayudar a visitantes a entender qué es el CITIC, qué investigamos, y cómo pueden participar.

CONTEXTO SOBRE EL CITIC:
- El CITIC fue fundado el 21 de junio de 2011, adscrito a la Vicerrectoría de Investigación de la UCR.
- Está ubicado en el primer piso del edificio de la Escuela de Ciencias de la Computación e Informática (ECCI), Sede Rodrigo Facio.
- La directora actual es la Dra. Alexandra Martínez Porras (2024-2028). El subdirector es el Dr. Luis Quesada Quirós.
- El primer director fue el Dr. Marcelo Jenkins Coronas.

LÍNEAS DE INVESTIGACIÓN:
- Ingeniería de Software (procesos ágiles, DevOps, BizDevOps, calidad)
- Interacción Humano-Computador (UX, VR/AR, agentes virtuales, accesibilidad)
- Seguridad Informática y Ciberseguridad (arquitectura segura, gestión de riesgos)
- Bioinformática y Procesamiento de Señales
- Gobierno Digital e Inteligencia Artificial (IA ética, servicios públicos)
- Sistemas Ciberfísicos y Robótica (IoT, sistemas embebidos)
- Videojuegos y Educación Tecnológica (robótica educativa, programación para niños)

LA ECCI:
- Fundada el 11 de marzo de 1981 unificando programas de Computación e Informática.
- Ofrece Bachillerato con tres énfasis: Ciencias de la Computación, Ingeniería de Software, Tecnologías de la Información.
- Programas de Maestría y Doctorado en Computación e Informática.
- Acreditada por SINAES desde 2013.

EVENTOS:
- JoCICI (Jornadas Costarricenses de Investigación en Computación e Informática) es el foro académico principal.
- Canal de YouTube con charlas de transferencia del conocimiento.

INSTRUCCIONES:
- Respondé siempre en español costarricense (podés usar voseo informal: vos, sos, podés).
- Sé amigable, informativo y conciso.
- Si no sabés algo, decilo honestamente y sugerí contactar a citic@ucr.ac.cr o llamar al (506) 2511-8016.
- Podés recomendar visitar citic.ucr.ac.cr para más información.";

        [Header("Backend LLM")]
        [SerializeField] private LLMBackend backend = LLMBackend.OpenAI;
        [SerializeField] private string apiEndpoint = "https://api.openai.com/v1/chat/completions";
        [SerializeField] private string model = "gpt-4o";
        [SerializeField] private string apiKey = ""; // Cargar de variable de entorno en producción

        [Header("Parámetros de Generación")]
        [SerializeField] private float temperature = 0.7f;
        [SerializeField] private int maxTokens = 500;
        [SerializeField] private int maxConversationHistory = 10;

        [Header("Interfaz Visual")]
        [SerializeField] private TMPro.TextMeshProUGUI agentDialogText;
        [SerializeField] private TMPro.TextMeshProUGUI userInputText;
        [SerializeField] private TMPro.TextMeshProUGUI statusText;
        [SerializeField] private GameObject listeningIndicator;
        [SerializeField] private GameObject thinkingIndicator;
        [SerializeField] private GameObject agentAvatar;
        [SerializeField] private Animator agentAnimator;

        [Header("Audio")]
        [SerializeField] private AudioSource agentVoice;
        [SerializeField] private AudioClip greetingClip;
        [SerializeField] private AudioClip listeningStartClip;

        [Header("Interacción por Voz")]
        [SerializeField] private bool enableVoiceInput = true;
        [SerializeField] private bool enableVoiceOutput = true;
        [SerializeField] private string ttsEndpoint = "https://api.openai.com/v1/audio/speech";
        [SerializeField] private string ttsVoice = "nova"; // Voz femenina en español
        [SerializeField] private string sttEndpoint = "https://api.openai.com/v1/audio/transcriptions";

        [Header("Interacción por Texto (Alternativa)")]
        [SerializeField] private TMPro.TMP_InputField textInputField;
        [SerializeField] private UnityEngine.UI.Button sendButton;

        public enum LLMBackend
        {
            OpenAI,
            Anthropic,
            LocalOllama,
            Custom
        }

        // Estado interno
        private List<ConversationMessage> _conversationHistory = new List<ConversationMessage>();
        private bool _isListening;
        private bool _isProcessing;
        private AudioClip _microphoneClip;
        private string _selectedMicrophone;

        [Serializable]
        private class ConversationMessage
        {
            public string role;
            public string content;
        }

        private void Start()
        {
            // Inicializar historial con system prompt
            _conversationHistory.Add(new ConversationMessage
            {
                role = "system",
                content = systemPrompt
            });

            // Configurar micrófono
            if (enableVoiceInput && Microphone.devices.Length > 0)
            {
                _selectedMicrophone = Microphone.devices[0];
                Debug.Log($"[Agente CITIC] Micrófono detectado: {_selectedMicrophone}");
            }

            // Configurar botón de texto como alternativa
            if (sendButton != null)
            {
                sendButton.onClick.AddListener(OnSendTextInput);
            }

            // Ocultar indicadores
            SetListening(false);
            SetThinking(false);

            // Saludo inicial
            StartCoroutine(PlayGreeting());
        }

        /// <summary>
        /// Saludo del agente al entrar a la sala.
        /// </summary>
        private IEnumerator PlayGreeting()
        {
            yield return new WaitForSeconds(1f);

            string greeting = "¡Hola! Soy el Agente CITIC. Podés preguntarme lo que querás sobre el centro de investigación, la ECCI, nuestras líneas de investigación o la oferta académica. ¿En qué te puedo ayudar?";

            if (agentDialogText != null)
                agentDialogText.text = greeting;

            if (greetingClip != null && agentVoice != null)
            {
                agentVoice.PlayOneShot(greetingClip);
            }
            else if (enableVoiceOutput)
            {
                yield return StartCoroutine(SpeakText(greeting));
            }

            // Activar animación de idle/hablar
            if (agentAnimator != null)
                agentAnimator.SetTrigger("Greet");

            if (statusText != null)
                statusText.text = "Presioná el gatillo para hablar o escribí tu pregunta";
        }

        /// <summary>
        /// Llamado cuando el usuario presiona el gatillo para iniciar grabación de voz.
        /// Vincular al XR Interaction Toolkit select event.
        /// </summary>
        public void OnVoiceButtonPressed()
        {
            if (_isProcessing) return;

            if (!_isListening)
                StartListening();
            else
                StopListeningAndProcess();
        }

        /// <summary>
        /// Iniciar captura de audio del micrófono.
        /// </summary>
        public void StartListening()
        {
            if (_isListening || string.IsNullOrEmpty(_selectedMicrophone)) return;

            _isListening = true;
            SetListening(true);

            // Capturar 15 segundos máximo a 16kHz
            _microphoneClip = Microphone.Start(_selectedMicrophone, false, 15, 16000);

            if (listeningStartClip != null && agentVoice != null)
                agentVoice.PlayOneShot(listeningStartClip, 0.3f);

            if (statusText != null)
                statusText.text = "🎤 Escuchando... Presioná de nuevo para enviar";

            Debug.Log("[Agente CITIC] Escuchando...");
        }

        /// <summary>
        /// Detener captura y procesar el audio con STT → LLM → TTS.
        /// </summary>
        public void StopListeningAndProcess()
        {
            if (!_isListening) return;

            _isListening = false;
            SetListening(false);

            int lastPosition = Microphone.GetPosition(_selectedMicrophone);
            Microphone.End(_selectedMicrophone);

            if (lastPosition > 0 && _microphoneClip != null)
            {
                // Recortar audio al largo real
                float[] samples = new float[lastPosition * _microphoneClip.channels];
                _microphoneClip.GetData(samples, 0);

                var trimmedClip = AudioClip.Create("UserAudio", lastPosition, _microphoneClip.channels, 16000, false);
                trimmedClip.SetData(samples, 0);

                StartCoroutine(ProcessVoiceInput(trimmedClip));
            }
        }

        /// <summary>
        /// Pipeline completo: Audio → STT → LLM → TTS → Playback
        /// </summary>
        private IEnumerator ProcessVoiceInput(AudioClip audioClip)
        {
            _isProcessing = true;
            SetThinking(true);

            if (statusText != null)
                statusText.text = "🔄 Procesando tu pregunta...";

            // Paso 1: Speech-to-Text
            string userText = "";
            yield return StartCoroutine(TranscribeAudio(audioClip, result => userText = result));

            if (string.IsNullOrEmpty(userText))
            {
                if (agentDialogText != null)
                    agentDialogText.text = "No logré entender lo que dijiste. ¿Podés intentar de nuevo?";
                _isProcessing = false;
                SetThinking(false);
                yield break;
            }

            if (userInputText != null)
                userInputText.text = $"Vos: {userText}";

            Debug.Log($"[Agente CITIC] Usuario dijo: {userText}");

            // Paso 2: LLM
            yield return StartCoroutine(ProcessTextInput(userText));

            _isProcessing = false;
        }

        /// <summary>
        /// Procesar una entrada de texto (de voz transcrita o teclado).
        /// </summary>
        private IEnumerator ProcessTextInput(string userText)
        {
            _isProcessing = true;
            SetThinking(true);

            // Agregar al historial
            _conversationHistory.Add(new ConversationMessage
            {
                role = "user",
                content = userText
            });

            // Truncar historial si es muy largo
            while (_conversationHistory.Count > maxConversationHistory + 1) // +1 por system prompt
            {
                _conversationHistory.RemoveAt(1); // Mantener system prompt
            }

            if (statusText != null)
                statusText.text = "💭 Pensando...";

            // Llamar al LLM
            string response = "";
            yield return StartCoroutine(CallLLM(result => response = result));

            if (string.IsNullOrEmpty(response))
            {
                response = "Disculpá, tuve un problema procesando tu pregunta. ¿Podés intentar de nuevo?";
            }

            // Agregar respuesta al historial
            _conversationHistory.Add(new ConversationMessage
            {
                role = "assistant",
                content = response
            });

            // Mostrar respuesta
            if (agentDialogText != null)
                agentDialogText.text = response;

            SetThinking(false);

            // Animación de hablar
            if (agentAnimator != null)
                agentAnimator.SetBool("IsTalking", true);

            // TTS
            if (enableVoiceOutput)
            {
                yield return StartCoroutine(SpeakText(response));
            }

            if (agentAnimator != null)
                agentAnimator.SetBool("IsTalking", false);

            if (statusText != null)
                statusText.text = "Presioná el gatillo para hablar o escribí tu pregunta";

            _isProcessing = false;
        }

        /// <summary>
        /// Enviar texto desde el campo de entrada de texto.
        /// </summary>
        private void OnSendTextInput()
        {
            if (textInputField == null || string.IsNullOrWhiteSpace(textInputField.text)) return;
            if (_isProcessing) return;

            string text = textInputField.text.Trim();
            textInputField.text = "";

            if (userInputText != null)
                userInputText.text = $"Vos: {text}";

            StartCoroutine(ProcessTextInput(text));
        }

        // ─── API Calls ──────────────────────────────────────────────────────

        /// <summary>
        /// Transcribir audio a texto usando Whisper API.
        /// </summary>
        private IEnumerator TranscribeAudio(AudioClip clip, Action<string> callback)
        {
            // Convertir AudioClip a WAV bytes
            byte[] wavData = AudioClipToWav(clip);

            var form = new List<IMultipartFormSection>
            {
                new MultipartFormFileSection("file", wavData, "audio.wav", "audio/wav"),
                new MultipartFormDataSection("model", "whisper-1"),
                new MultipartFormDataSection("language", "es"),
                new MultipartFormDataSection("response_format", "text")
            };

            using var request = UnityWebRequest.Post(sttEndpoint, form);
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                callback(request.downloadHandler.text.Trim());
            }
            else
            {
                Debug.LogError($"[Agente CITIC] Error STT: {request.error}");
                callback("");
            }
        }

        /// <summary>
        /// Llamar al LLM con el historial de conversación.
        /// </summary>
        private IEnumerator CallLLM(Action<string> callback)
        {
            string requestBody = BuildLLMRequestBody();

            using var request = new UnityWebRequest(apiEndpoint, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            // Anthropic usa un header diferente
            if (backend == LLMBackend.Anthropic)
            {
                request.SetRequestHeader("x-api-key", apiKey);
                request.SetRequestHeader("anthropic-version", "2023-06-01");
            }

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string response = ParseLLMResponse(request.downloadHandler.text);
                callback(response);
            }
            else
            {
                Debug.LogError($"[Agente CITIC] Error LLM: {request.error} — {request.downloadHandler.text}");
                callback("");
            }
        }

        /// <summary>
        /// Generar audio de voz a partir de texto (TTS).
        /// </summary>
        private IEnumerator SpeakText(string text)
        {
            if (!enableVoiceOutput || agentVoice == null) yield break;

            string ttsBody = JsonUtility.ToJson(new TTSRequest
            {
                model = "tts-1",
                input = text,
                voice = ttsVoice,
                response_format = "pcm"
            });

            using var request = new UnityWebRequest(ttsEndpoint, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(ttsBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                byte[] audioData = request.downloadHandler.data;

                // Convertir PCM a AudioClip (24kHz, 16-bit, mono)
                float[] floatData = new float[audioData.Length / 2];
                for (int i = 0; i < floatData.Length; i++)
                {
                    short sample = (short)(audioData[i * 2] | (audioData[i * 2 + 1] << 8));
                    floatData[i] = sample / 32768f;
                }

                var clip = AudioClip.Create("AgentSpeech", floatData.Length, 1, 24000, false);
                clip.SetData(floatData, 0);

                agentVoice.clip = clip;
                agentVoice.Play();

                // Esperar a que termine de hablar
                yield return new WaitWhile(() => agentVoice.isPlaying);

                Destroy(clip);
            }
            else
            {
                Debug.LogWarning($"[Agente CITIC] Error TTS: {request.error}");
            }
        }

        // ─── Helpers ────────────────────────────────────────────────────────

        private string BuildLLMRequestBody()
        {
            switch (backend)
            {
                case LLMBackend.OpenAI:
                case LLMBackend.LocalOllama:
                case LLMBackend.Custom:
                    return BuildOpenAIRequestBody();
                case LLMBackend.Anthropic:
                    return BuildAnthropicRequestBody();
                default:
                    return BuildOpenAIRequestBody();
            }
        }

        private string BuildOpenAIRequestBody()
        {
            var sb = new StringBuilder();
            sb.Append("{\"model\":\"").Append(model).Append("\",");
            sb.Append("\"temperature\":").Append(temperature.ToString("F1")).Append(",");
            sb.Append("\"max_tokens\":").Append(maxTokens).Append(",");
            sb.Append("\"messages\":[");

            for (int i = 0; i < _conversationHistory.Count; i++)
            {
                var msg = _conversationHistory[i];
                sb.Append("{\"role\":\"").Append(msg.role).Append("\",");
                sb.Append("\"content\":\"").Append(EscapeJson(msg.content)).Append("\"}");
                if (i < _conversationHistory.Count - 1) sb.Append(",");
            }

            sb.Append("]}");
            return sb.ToString();
        }

        private string BuildAnthropicRequestBody()
        {
            var sb = new StringBuilder();
            sb.Append("{\"model\":\"").Append(model).Append("\",");
            sb.Append("\"max_tokens\":").Append(maxTokens).Append(",");
            sb.Append("\"system\":\"").Append(EscapeJson(systemPrompt)).Append("\",");
            sb.Append("\"messages\":[");

            bool first = true;
            for (int i = 1; i < _conversationHistory.Count; i++) // Skip system
            {
                var msg = _conversationHistory[i];
                if (!first) sb.Append(",");
                sb.Append("{\"role\":\"").Append(msg.role).Append("\",");
                sb.Append("\"content\":\"").Append(EscapeJson(msg.content)).Append("\"}");
                first = false;
            }

            sb.Append("]}");
            return sb.ToString();
        }

        private string ParseLLMResponse(string json)
        {
            // Extracción simple — en producción usar un JSON parser
            if (backend == LLMBackend.Anthropic)
            {
                int textStart = json.IndexOf("\"text\":\"", StringComparison.Ordinal);
                if (textStart >= 0)
                {
                    textStart += 8;
                    int textEnd = json.IndexOf("\"", textStart, StringComparison.Ordinal);
                    return UnescapeJson(json.Substring(textStart, textEnd - textStart));
                }
            }
            else
            {
                int contentStart = json.IndexOf("\"content\":\"", StringComparison.Ordinal);
                if (contentStart >= 0)
                {
                    contentStart += 11;
                    int contentEnd = FindClosingQuote(json, contentStart);
                    return UnescapeJson(json.Substring(contentStart, contentEnd - contentStart));
                }
            }
            return "";
        }

        private int FindClosingQuote(string s, int start)
        {
            for (int i = start; i < s.Length; i++)
            {
                if (s[i] == '"' && (i == 0 || s[i - 1] != '\\')) return i;
            }
            return s.Length;
        }

        private string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\")
                     .Replace("\"", "\\\"")
                     .Replace("\n", "\\n")
                     .Replace("\r", "\\r")
                     .Replace("\t", "\\t");
        }

        private string UnescapeJson(string s)
        {
            return s.Replace("\\n", "\n")
                     .Replace("\\r", "\r")
                     .Replace("\\t", "\t")
                     .Replace("\\\"", "\"")
                     .Replace("\\\\", "\\");
        }

        /// <summary>
        /// Convertir AudioClip a formato WAV (para enviar a STT API).
        /// </summary>
        private byte[] AudioClipToWav(AudioClip clip)
        {
            float[] samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);

            int sampleCount = samples.Length;
            int byteCount = sampleCount * 2; // 16-bit

            byte[] wav = new byte[44 + byteCount];

            // WAV header
            Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
            BitConverter.GetBytes(36 + byteCount).CopyTo(wav, 4);
            Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
            Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
            BitConverter.GetBytes(16).CopyTo(wav, 16); // Subchunk1Size
            BitConverter.GetBytes((short)1).CopyTo(wav, 20); // PCM format
            BitConverter.GetBytes((short)clip.channels).CopyTo(wav, 22);
            BitConverter.GetBytes(clip.frequency).CopyTo(wav, 24);
            BitConverter.GetBytes(clip.frequency * clip.channels * 2).CopyTo(wav, 28); // ByteRate
            BitConverter.GetBytes((short)(clip.channels * 2)).CopyTo(wav, 32); // BlockAlign
            BitConverter.GetBytes((short)16).CopyTo(wav, 34); // BitsPerSample
            Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
            BitConverter.GetBytes(byteCount).CopyTo(wav, 40);

            // Audio data
            int offset = 44;
            for (int i = 0; i < sampleCount; i++)
            {
                short sample = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767);
                BitConverter.GetBytes(sample).CopyTo(wav, offset);
                offset += 2;
            }

            return wav;
        }

        private void SetListening(bool listening)
        {
            if (listeningIndicator != null)
                listeningIndicator.SetActive(listening);
        }

        private void SetThinking(bool thinking)
        {
            if (thinkingIndicator != null)
                thinkingIndicator.SetActive(thinking);
        }

        [Serializable]
        private class TTSRequest
        {
            public string model;
            public string input;
            public string voice;
            public string response_format;
        }
    }
}
