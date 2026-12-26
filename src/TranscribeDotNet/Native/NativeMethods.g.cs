using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Runtime.InteropServices;

[assembly: GeneratedCode("ClangSharp", "23.1.5.0")]

#pragma warning disable CS0649
namespace TranscribeDotNet.Native;

[NativeTypeName("unsigned int")]
internal enum transcribe_status : uint
{
    TRANSCRIBE_OK = 0,
    TRANSCRIBE_ERR_INVALID_ARG = 1,
    TRANSCRIBE_ERR_NOT_IMPLEMENTED = 2,
    TRANSCRIBE_ERR_FILE_NOT_FOUND = 3,
    TRANSCRIBE_ERR_GGUF = 4,
    TRANSCRIBE_ERR_UNSUPPORTED_ARCH = 5,
    TRANSCRIBE_ERR_UNSUPPORTED_VARIANT = 6,
    TRANSCRIBE_ERR_OOM = 7,
    TRANSCRIBE_ERR_BACKEND = 8,
    TRANSCRIBE_ERR_SAMPLE_RATE = 9,
    TRANSCRIBE_ERR_UNSUPPORTED_LANGUAGE = 10,
    TRANSCRIBE_ERR_UNSUPPORTED_TASK = 11,
    TRANSCRIBE_ERR_UNSUPPORTED_TIMESTAMPS = 12,
    TRANSCRIBE_ERR_ABORTED = 13,
    TRANSCRIBE_ERR_BAD_STRUCT_SIZE = 14,
    TRANSCRIBE_ERR_UNSUPPORTED_PNC = 15,
    TRANSCRIBE_ERR_UNSUPPORTED_ITN = 16,
    TRANSCRIBE_ERR_INPUT_TOO_LONG = 17,
    TRANSCRIBE_ERR_OUTPUT_TRUNCATED = 18,
    TRANSCRIBE_ERR_OUTPUT_REPETITION = 19,
    TRANSCRIBE_ERR_UNSUPPORTED_ROLE = 20,
    TRANSCRIBE_ERR_INPUT_TOO_SHORT = 21,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_abi_struct : uint
{
    TRANSCRIBE_ABI_MODEL_LOAD_PARAMS = 0,
    TRANSCRIBE_ABI_SESSION_PARAMS = 1,
    TRANSCRIBE_ABI_RUN_PARAMS = 2,
    TRANSCRIBE_ABI_STREAM_PARAMS = 3,
    TRANSCRIBE_ABI_CAPABILITIES = 4,
    TRANSCRIBE_ABI_TIMINGS = 5,
    TRANSCRIBE_ABI_SEGMENT = 6,
    TRANSCRIBE_ABI_WORD = 7,
    TRANSCRIBE_ABI_TOKEN = 8,
    TRANSCRIBE_ABI_STREAM_UPDATE = 9,
    TRANSCRIBE_ABI_STREAM_TEXT = 10,
    TRANSCRIBE_ABI_SESSION_LIMITS = 11,
    TRANSCRIBE_ABI_EXT = 12,
    TRANSCRIBE_ABI_DEVICE_INFO = 13,
    TRANSCRIBE_ABI_SPEAKER_SEGMENT = 14,
    TRANSCRIBE_ABI_BACKEND_INIT_PARAMS = 15,
    TRANSCRIBE_ABI_DIARIZE_INFO = 16,
    TRANSCRIBE_ABI_DIARIZE_SESSION_PARAMS = 17,
    TRANSCRIBE_ABI_DIARIZE_PARAMS = 18,
    TRANSCRIBE_ABI_LANGID_INFO = 19,
    TRANSCRIBE_ABI_LANGID_SESSION_PARAMS = 20,
    TRANSCRIBE_ABI_LANGID_PARAMS = 21,
    TRANSCRIBE_ABI_LANGID_RESULT = 22,
    TRANSCRIBE_ABI_LANGID_CANDIDATE = 23,
    TRANSCRIBE_ABI_VAD_INFO = 24,
    TRANSCRIBE_ABI_VAD_SESSION_PARAMS = 25,
    TRANSCRIBE_ABI_VAD_PARAMS = 26,
    TRANSCRIBE_ABI_VAD_RESULT = 27,
    TRANSCRIBE_ABI_VAD_SEGMENT = 28,
    TRANSCRIBE_ABI_TURN_INFO = 29,
    TRANSCRIBE_ABI_TURN_SESSION_PARAMS = 30,
    TRANSCRIBE_ABI_TURN_PARAMS = 31,
    TRANSCRIBE_ABI_TURN_RESULT = 32,
    TRANSCRIBE_ABI_DIARIZE_RESULT = 33,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_log_level : uint
{
    TRANSCRIBE_LOG_LEVEL_NONE = 0,
    TRANSCRIBE_LOG_LEVEL_INFO = 1,
    TRANSCRIBE_LOG_LEVEL_WARN = 2,
    TRANSCRIBE_LOG_LEVEL_ERROR = 3,
    TRANSCRIBE_LOG_LEVEL_DEBUG = 4,
    TRANSCRIBE_LOG_LEVEL_CONT = 5,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_task : uint
{
    TRANSCRIBE_TASK_TRANSCRIBE = 0,
    TRANSCRIBE_TASK_TRANSLATE = 1,
    TRANSCRIBE_TASK_INSTRUCT = 2,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_timestamp_kind : uint
{
    TRANSCRIBE_TIMESTAMPS_NONE = 0,
    TRANSCRIBE_TIMESTAMPS_AUTO = 1,
    TRANSCRIBE_TIMESTAMPS_SEGMENT = 2,
    TRANSCRIBE_TIMESTAMPS_WORD = 3,
    TRANSCRIBE_TIMESTAMPS_TOKEN = 4,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_kv_type : uint
{
    TRANSCRIBE_KV_TYPE_AUTO = 0,
    TRANSCRIBE_KV_TYPE_F32 = 1,
    TRANSCRIBE_KV_TYPE_F16 = 2,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_pnc_mode : uint
{
    TRANSCRIBE_PNC_MODE_DEFAULT = 0,
    TRANSCRIBE_PNC_MODE_OFF = 1,
    TRANSCRIBE_PNC_MODE_ON = 2,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_itn_mode : uint
{
    TRANSCRIBE_ITN_MODE_DEFAULT = 0,
    TRANSCRIBE_ITN_MODE_OFF = 1,
    TRANSCRIBE_ITN_MODE_ON = 2,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_diarize_mode : uint
{
    TRANSCRIBE_DIARIZE_MODE_DEFAULT = 0,
    TRANSCRIBE_DIARIZE_MODE_OFF = 1,
    TRANSCRIBE_DIARIZE_MODE_ON = 2,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_transcript_style : uint
{
    TRANSCRIBE_TRANSCRIPT_STYLE_DEFAULT = 0,
    TRANSCRIBE_TRANSCRIPT_STYLE_VERBATIM = 1,
    TRANSCRIBE_TRANSCRIPT_STYLE_CLEAN = 2,
}

internal partial struct transcribe_model
{
}

internal partial struct transcribe_session
{
}

internal partial struct transcribe_ext
{
    [NativeTypeName("uint64_t")]
    public ulong size;

    [NativeTypeName("uint32_t")]
    public uint kind;
}

[NativeTypeName("unsigned int")]
internal enum transcribe_ext_slot : uint
{
    TRANSCRIBE_EXT_SLOT_RUN = 0,
    TRANSCRIBE_EXT_SLOT_STREAM = 1,
    TRANSCRIBE_EXT_SLOT_DIARIZE_RUN = 2,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_backend_request : uint
{
    TRANSCRIBE_BACKEND_AUTO = 0,
    TRANSCRIBE_BACKEND_CPU = 1,
    TRANSCRIBE_BACKEND_METAL = 2,
    TRANSCRIBE_BACKEND_VULKAN = 3,
    TRANSCRIBE_BACKEND_CPU_ACCEL = 4,
    TRANSCRIBE_BACKEND_CUDA = 5,
    TRANSCRIBE_BACKEND_ROCM = 6,
}

internal unsafe partial struct transcribe_backend_init_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("const char *")]
    public sbyte* artifact_dir;

    [NativeTypeName("uint32_t")]
    public uint allowed_backends;
}

internal partial struct transcribe_device
{
}

[NativeTypeName("unsigned int")]
internal enum transcribe_device_type : uint
{
    TRANSCRIBE_DEVICE_TYPE_CPU = 0,
    TRANSCRIBE_DEVICE_TYPE_GPU = 1,
    TRANSCRIBE_DEVICE_TYPE_IGPU = 2,
    TRANSCRIBE_DEVICE_TYPE_ACCEL = 3,
}

internal unsafe partial struct transcribe_device_info
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("const char *")]
    public sbyte* name;

    [NativeTypeName("const char *")]
    public sbyte* description;

    [NativeTypeName("const char *")]
    public sbyte* kind;

    [NativeTypeName("const char *")]
    public sbyte* device_id;

    [NativeTypeName("uint64_t")]
    public ulong memory_total;

    [NativeTypeName("uint64_t")]
    public ulong memory_free;

    public transcribe_device_type device_type;

    [NativeTypeName("const char *")]
    public sbyte* device_uuid;
}

internal unsafe partial struct transcribe_model_load_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public transcribe_backend_request backend;

    [NativeTypeName("transcribe_device_t")]
    public transcribe_device* device;

    [NativeTypeName("_Bool")]
    public byte no_mmap;

    [NativeTypeName("_Bool")]
    public byte metadata_only;
}

internal partial struct transcribe_session_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public int n_threads;

    public transcribe_kv_type kv_type;

    [NativeTypeName("int32_t")]
    public int n_ctx;
}

internal unsafe partial struct transcribe_run_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public transcribe_task task;

    public transcribe_timestamp_kind timestamps;

    [NativeTypeName("enum transcribe_pnc_mode")]
    public transcribe_pnc_mode pnc;

    [NativeTypeName("enum transcribe_itn_mode")]
    public transcribe_itn_mode itn;

    [NativeTypeName("enum transcribe_diarize_mode")]
    public transcribe_diarize_mode diarize;

    [NativeTypeName("const char *")]
    public sbyte* language;

    [NativeTypeName("const char *")]
    public sbyte* target_language;

    [NativeTypeName("_Bool")]
    public byte keep_special_tags;

    [NativeTypeName("const struct transcribe_ext *")]
    public transcribe_ext* family;

    [NativeTypeName("int32_t")]
    public int spec_k_drafts;

    [NativeTypeName("const char *const *")]
    public sbyte** vocabulary;

    [NativeTypeName("int32_t")]
    public int n_vocabulary;

    [NativeTypeName("const char *")]
    public sbyte* prompt;

    [NativeTypeName("const char *")]
    public sbyte* prefix;

    [NativeTypeName("enum transcribe_transcript_style")]
    public transcribe_transcript_style transcript_style;
}

internal unsafe partial struct transcribe_capabilities
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int native_sample_rate;

    public int n_languages;

    [NativeTypeName("const char *const *")]
    public sbyte** languages;

    public transcribe_timestamp_kind max_timestamp_kind;

    [NativeTypeName("_Bool")]
    public byte supports_language_detect;

    [NativeTypeName("_Bool")]
    public byte supports_translate;

    [NativeTypeName("_Bool")]
    public byte supports_streaming;

    [NativeTypeName("_Bool")]
    public byte supports_spec_decode;

    [NativeTypeName("int64_t")]
    public long max_audio_ms;

    public int n_translate_target_languages;

    [NativeTypeName("const char *const *")]
    public sbyte** translate_target_languages;
}

[NativeTypeName("unsigned int")]
internal enum transcribe_role : uint
{
    TRANSCRIBE_ROLE_ASR = 1U << 0,
    TRANSCRIBE_ROLE_DIARIZE = 1U << 1,
    TRANSCRIBE_ROLE_LANGID = 1U << 2,
    TRANSCRIBE_ROLE_VAD = 1U << 3,
    TRANSCRIBE_ROLE_TURN = 1U << 4,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_feature : uint
{
    TRANSCRIBE_FEATURE_INITIAL_PROMPT = 0,
    TRANSCRIBE_FEATURE_TEMPERATURE_FALLBACK = 1,
    TRANSCRIBE_FEATURE_LONG_FORM = 2,
    TRANSCRIBE_FEATURE_CANCELLATION = 3,
    TRANSCRIBE_FEATURE_PNC = 4,
    TRANSCRIBE_FEATURE_ITN = 5,
    TRANSCRIBE_FEATURE_DIARIZATION = 6,
    TRANSCRIBE_FEATURE_VOCABULARY = 7,
    TRANSCRIBE_FEATURE_CONTEXT_PROMPT = 8,
    TRANSCRIBE_FEATURE_INSTRUCT = 9,
    TRANSCRIBE_FEATURE_TRANSCRIPT_PREFIX = 10,
    TRANSCRIBE_FEATURE_TRANSCRIPT_STYLE = 11,
}

internal partial struct transcribe_session_limits
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int effective_n_ctx;

    [NativeTypeName("int64_t")]
    public long effective_max_audio_ms;

    [NativeTypeName("int64_t")]
    public long max_kv_bytes;
}

[NativeTypeName("unsigned int")]
internal enum transcribe_stream_state : uint
{
    TRANSCRIBE_STREAM_IDLE = 0,
    TRANSCRIBE_STREAM_ACTIVE = 1,
    TRANSCRIBE_STREAM_FINISHED = 2,
    TRANSCRIBE_STREAM_FAILED = 3,
}

[NativeTypeName("unsigned int")]
internal enum transcribe_stream_commit_policy : uint
{
    TRANSCRIBE_STREAM_COMMIT_AUTO = 0,
    TRANSCRIBE_STREAM_COMMIT_ON_FINALIZE = 1,
    TRANSCRIBE_STREAM_COMMIT_STABLE_PREFIX = 2,
}

internal unsafe partial struct transcribe_stream_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("const struct transcribe_ext *")]
    public transcribe_ext* family;

    public transcribe_stream_commit_policy commit_policy;

    [NativeTypeName("uint32_t")]
    public uint stable_prefix_agreement_n;
}

internal partial struct transcribe_stream_update
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("_Bool")]
    public byte result_changed;

    [NativeTypeName("_Bool")]
    public byte is_final;

    [NativeTypeName("int32_t")]
    public int revision;

    [NativeTypeName("int64_t")]
    public long input_received_ms;

    [NativeTypeName("int64_t")]
    public long audio_committed_ms;

    [NativeTypeName("int64_t")]
    public long buffered_ms;

    [NativeTypeName("_Bool")]
    public byte committed_changed;

    [NativeTypeName("_Bool")]
    public byte tentative_changed;
}

internal unsafe partial struct transcribe_stream_text
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("const char *")]
    public sbyte* full_text;

    [NativeTypeName("uint64_t")]
    public ulong full_text_bytes;

    [NativeTypeName("const char *")]
    public sbyte* committed_text;

    [NativeTypeName("uint64_t")]
    public ulong committed_text_bytes;

    [NativeTypeName("const char *")]
    public sbyte* tentative_text;

    [NativeTypeName("uint64_t")]
    public ulong tentative_text_bytes;

    [NativeTypeName("uint64_t")]
    public ulong raw_tentative_start_bytes;
}

internal partial struct transcribe_timings
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public float load_ms;

    public float mel_ms;

    public float encode_ms;

    public float decode_ms;
}

internal unsafe partial struct transcribe_segment
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int64_t")]
    public long t0_ms;

    [NativeTypeName("int64_t")]
    public long t1_ms;

    public int first_word;

    public int n_words;

    public int first_token;

    public int n_tokens;

    [NativeTypeName("const char *")]
    public sbyte* text;

    [NativeTypeName("int32_t")]
    public int speaker_id;
}

internal unsafe partial struct transcribe_word
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int64_t")]
    public long t0_ms;

    [NativeTypeName("int64_t")]
    public long t1_ms;

    public int seg_index;

    public int first_token;

    public int n_tokens;

    [NativeTypeName("const char *")]
    public sbyte* text;
}

internal unsafe partial struct transcribe_token
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public int id;

    public float p;

    [NativeTypeName("int64_t")]
    public long t0_ms;

    [NativeTypeName("int64_t")]
    public long t1_ms;

    public int seg_index;

    public int word_index;

    [NativeTypeName("const char *")]
    public sbyte* text;
}

internal partial struct transcribe_speaker_segment
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int64_t")]
    public long t0_ms;

    [NativeTypeName("int64_t")]
    public long t1_ms;

    [NativeTypeName("int32_t")]
    public int speaker_id;

    public float p;
}

internal partial struct transcribe_diarize_session
{
}

internal partial struct transcribe_diarize_info
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int sample_rate;

    [NativeTypeName("int32_t")]
    public int max_speakers;

    [NativeTypeName("_Bool")]
    public byte supports_streaming;
}

internal partial struct transcribe_diarize_session_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int n_threads;
}

internal unsafe partial struct transcribe_diarize_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("const struct transcribe_ext *")]
    public transcribe_ext* family;
}

internal partial struct transcribe_diarize_result
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int64_t")]
    public long processed_ms;

    [NativeTypeName("int32_t")]
    public int n_segments;
}

internal partial struct transcribe_langid_session
{
}

internal partial struct transcribe_langid_info
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int sample_rate;

    [NativeTypeName("int32_t")]
    public int n_labels;

    [NativeTypeName("int32_t")]
    public int min_audio_ms;

    [NativeTypeName("int32_t")]
    public int max_audio_ms;
}

internal partial struct transcribe_langid_session_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int n_threads;
}

internal unsafe partial struct transcribe_langid_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("const char *const *")]
    public sbyte** allowed;

    [NativeTypeName("int32_t")]
    public int n_allowed;
}

internal partial struct transcribe_langid_result
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int n_candidates;

    public float allowed_mass;
}

internal unsafe partial struct transcribe_langid_candidate
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int index;

    [NativeTypeName("const char *")]
    public sbyte* code;

    [NativeTypeName("const char *")]
    public sbyte* name;

    public float p;

    public float logit;
}

internal partial struct transcribe_moonshine_streaming_stream_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    [NativeTypeName("int32_t")]
    public int min_decode_interval_ms;
}

[NativeTypeName("unsigned int")]
internal enum transcribe_nemotron3_diar_preset : uint
{
    TRANSCRIBE_NEMOTRON3_DIAR_PRESET_DEFAULT = 0,
    TRANSCRIBE_NEMOTRON3_DIAR_PRESET_VERY_HIGH_LATENCY = 1,
    TRANSCRIBE_NEMOTRON3_DIAR_PRESET_LOW_LATENCY = 2,
    TRANSCRIBE_NEMOTRON3_DIAR_PRESET_VERY_LOW_LATENCY = 3,
    TRANSCRIBE_NEMOTRON3_DIAR_PRESET_ULTRA_LOW_LATENCY = 4,
}

internal partial struct transcribe_nemotron3_diar_diarize_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    public transcribe_nemotron3_diar_preset preset;
}

internal partial struct transcribe_parakeet_stream_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    [NativeTypeName("int32_t")]
    public int att_context_right;
}

internal partial struct transcribe_parakeet_buffered_stream_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    [NativeTypeName("int32_t")]
    public int left_ms;

    [NativeTypeName("int32_t")]
    public int chunk_ms;

    [NativeTypeName("int32_t")]
    public int right_ms;
}

[NativeTypeName("unsigned int")]
internal enum transcribe_sortformer_preset : uint
{
    TRANSCRIBE_SORTFORMER_PRESET_DEFAULT = 0,
    TRANSCRIBE_SORTFORMER_PRESET_VERY_HIGH_LATENCY = 1,
    TRANSCRIBE_SORTFORMER_PRESET_HIGH_LATENCY = 2,
    TRANSCRIBE_SORTFORMER_PRESET_LOW_LATENCY = 3,
}

internal partial struct transcribe_sortformer_diarize_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    public transcribe_sortformer_preset preset;
}

internal partial struct transcribe_turn_session
{
}

internal partial struct transcribe_turn_info
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int sample_rate;

    [NativeTypeName("int32_t")]
    public int max_audio_ms;

    [NativeTypeName("int32_t")]
    public int frame_samples;

    [NativeTypeName("_Bool")]
    public byte has_speech;

    public double threshold;
}

internal partial struct transcribe_turn_session_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int n_threads;
}

internal partial struct transcribe_turn_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public double threshold;
}

internal partial struct transcribe_turn_result
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public float p;

    [NativeTypeName("_Bool")]
    public byte ended;

    [NativeTypeName("int32_t")]
    public int n_probs;

    [NativeTypeName("int64_t")]
    public long first_frame;

    [NativeTypeName("int32_t")]
    public int n_speech_probs;

    [NativeTypeName("int64_t")]
    public long speech_first_frame;
}

internal partial struct transcribe_vad_session
{
}

internal partial struct transcribe_vad_info
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int sample_rate;

    [NativeTypeName("int32_t")]
    public int frame_samples;
}

internal partial struct transcribe_vad_session_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int n_threads;
}

internal partial struct transcribe_vad_params
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    public double threshold;

    public double neg_threshold;

    [NativeTypeName("int32_t")]
    public int min_speech_ms;

    [NativeTypeName("int32_t")]
    public int min_silence_ms;

    [NativeTypeName("int32_t")]
    public int speech_pad_ms;

    [NativeTypeName("int32_t")]
    public int max_speech_ms;
}

internal partial struct transcribe_vad_result
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int32_t")]
    public int n_probs;

    [NativeTypeName("int64_t")]
    public long first_frame;

    [NativeTypeName("int32_t")]
    public int n_segments;
}

internal partial struct transcribe_vad_segment
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int64_t")]
    public long start_sample;

    [NativeTypeName("int64_t")]
    public long end_sample;
}

internal partial struct transcribe_voxtral_realtime_stream_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    [NativeTypeName("int32_t")]
    public int num_delay_tokens;

    [NativeTypeName("int32_t")]
    public int min_decode_interval_ms;
}

[NativeTypeName("unsigned int")]
internal enum transcribe_whisper_prompt_condition : uint
{
    TRANSCRIBE_WHISPER_PROMPT_FIRST_SEGMENT = 0,
    TRANSCRIBE_WHISPER_PROMPT_ALL_SEGMENTS = 1,
}

internal unsafe partial struct transcribe_whisper_run_ext
{
    [NativeTypeName("struct transcribe_ext")]
    public transcribe_ext ext;

    [NativeTypeName("const char *")]
    public sbyte* initial_prompt;

    [NativeTypeName("const int32_t *")]
    public int* prompt_tokens;

    [NativeTypeName("size_t")]
    public nuint n_prompt_tokens;

    [NativeTypeName("enum transcribe_whisper_prompt_condition")]
    public transcribe_whisper_prompt_condition prompt_condition;

    [NativeTypeName("_Bool")]
    public byte condition_on_prev_tokens;

    [NativeTypeName("int32_t")]
    public int max_prev_context_tokens;

    public float temperature;

    public float temperature_inc;

    public float compression_ratio_thold;

    public float logprob_thold;

    public float no_speech_thold;

    [NativeTypeName("uint32_t")]
    public uint seed;

    public float max_initial_timestamp;
}

internal partial struct transcribe_whisper_chunk_trace
{
    [NativeTypeName("uint64_t")]
    public ulong struct_size;

    [NativeTypeName("int64_t")]
    public long t0_ms;

    [NativeTypeName("int64_t")]
    public long t1_ms;

    public float temperature_used;

    public float compression_ratio;

    public float avg_logprob;

    public float no_speech_prob;

    [NativeTypeName("_Bool")]
    public byte no_speech_triggered;

    [NativeTypeName("int32_t")]
    public int n_fallbacks;
}

internal static unsafe partial class NativeMethods
{
    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_status_string(int status);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_version();

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_version_commit();

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("size_t")]
    public static extern nuint transcribe_abi_struct_size(transcribe_abi_struct which);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("size_t")]
    public static extern nuint transcribe_abi_struct_align(transcribe_abi_struct which);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_log_set([NativeTypeName("transcribe_log_callback")] delegate* unmanaged[Cdecl]<transcribe_log_level, sbyte*, void*, void> cb, void* userdata);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_ext_check([NativeTypeName("const struct transcribe_ext *")] transcribe_ext* ext, [NativeTypeName("uint32_t")] uint expected_kind, [NativeTypeName("uint64_t")] ulong min_size);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("_Bool")]
    public static extern byte transcribe_model_accepts_ext_kind([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, transcribe_ext_slot slot, [NativeTypeName("uint32_t")] uint kind);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_init_backends([NativeTypeName("const char *")] sbyte* artifact_dir);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_init_backends_default();

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_backend_init_params_init([NativeTypeName("struct transcribe_backend_init_params *")] transcribe_backend_init_params* p);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_init_backends_ex([NativeTypeName("const struct transcribe_backend_init_params *")] transcribe_backend_init_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("uint32_t")]
    public static extern uint transcribe_allowed_backends();

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_device_count();

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("transcribe_device_t")]
    public static extern transcribe_device* transcribe_device_get(int index);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_device_info_init([NativeTypeName("struct transcribe_device_info *")] transcribe_device_info* p);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_device_get_info([NativeTypeName("transcribe_device_t")] transcribe_device* device, [NativeTypeName("struct transcribe_device_info *")] transcribe_device_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("_Bool")]
    public static extern byte transcribe_backend_available(transcribe_backend_request kind);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("transcribe_device_t")]
    public static extern transcribe_device* transcribe_model_device([NativeTypeName("const struct transcribe_model *")] transcribe_model* model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_model_load_params_init([NativeTypeName("struct transcribe_model_load_params *")] transcribe_model_load_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_session_params_init([NativeTypeName("struct transcribe_session_params *")] transcribe_session_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_run_params_init([NativeTypeName("struct transcribe_run_params *")] transcribe_run_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_capabilities_init([NativeTypeName("struct transcribe_capabilities *")] transcribe_capabilities* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("uint32_t")]
    public static extern uint transcribe_model_roles([NativeTypeName("const struct transcribe_model *")] transcribe_model* model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_model_get_capabilities([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("struct transcribe_capabilities *")] transcribe_capabilities* out_caps);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("_Bool")]
    public static extern byte transcribe_model_supports([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, transcribe_feature feature);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_model_arch_string([NativeTypeName("const struct transcribe_model *")] transcribe_model* model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_model_variant_string([NativeTypeName("const struct transcribe_model *")] transcribe_model* model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_model_backend([NativeTypeName("const struct transcribe_model *")] transcribe_model* model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_model_meta_val_str([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const char *")] sbyte* key);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_model_load_file([NativeTypeName("const char *")] sbyte* path, [NativeTypeName("const struct transcribe_model_load_params *")] transcribe_model_load_params* @params, [NativeTypeName("struct transcribe_model **")] transcribe_model** out_model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_model_free([NativeTypeName("struct transcribe_model *")] transcribe_model* model);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_session_init([NativeTypeName("struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const struct transcribe_session_params *")] transcribe_session_params* @params, [NativeTypeName("struct transcribe_session **")] transcribe_session** out_session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_session_free([NativeTypeName("struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_open([NativeTypeName("const char *")] sbyte* path, [NativeTypeName("const struct transcribe_model_load_params *")] transcribe_model_load_params* load_params, [NativeTypeName("const struct transcribe_session_params *")] transcribe_session_params* session_params, [NativeTypeName("struct transcribe_session **")] transcribe_session** out_session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_close([NativeTypeName("struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const struct transcribe_model *")]
    public static extern transcribe_model* transcribe_get_model([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_run([NativeTypeName("struct transcribe_session *")] transcribe_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples, [NativeTypeName("const struct transcribe_run_params *")] transcribe_run_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_run_batch([NativeTypeName("struct transcribe_session *")] transcribe_session* session, [NativeTypeName("const float *const *")] float** pcm, [NativeTypeName("const int *")] int* n_samples, int n, [NativeTypeName("const struct transcribe_run_params *")] transcribe_run_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_set_abort_callback([NativeTypeName("struct transcribe_session *")] transcribe_session* session, [NativeTypeName("transcribe_abort_callback")] delegate* unmanaged[Cdecl]<void*, byte> cb, void* user_data);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("_Bool")]
    public static extern byte transcribe_was_aborted([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("_Bool")]
    public static extern byte transcribe_was_truncated([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_session_limits_init([NativeTypeName("struct transcribe_session_limits *")] transcribe_session_limits* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_session_get_limits([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, [NativeTypeName("struct transcribe_session_limits *")] transcribe_session_limits* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_stream_params_init([NativeTypeName("struct transcribe_stream_params *")] transcribe_stream_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_stream_update_init([NativeTypeName("struct transcribe_stream_update *")] transcribe_stream_update* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_stream_text_init([NativeTypeName("struct transcribe_stream_text *")] transcribe_stream_text* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_stream_get_text([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, [NativeTypeName("struct transcribe_stream_text *")] transcribe_stream_text* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_stream_begin([NativeTypeName("struct transcribe_session *")] transcribe_session* session, [NativeTypeName("const struct transcribe_run_params *")] transcribe_run_params* run_params, [NativeTypeName("const struct transcribe_stream_params *")] transcribe_stream_params* stream_params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_stream_feed([NativeTypeName("struct transcribe_session *")] transcribe_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples, [NativeTypeName("struct transcribe_stream_update *")] transcribe_stream_update* update);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_stream_finalize([NativeTypeName("struct transcribe_session *")] transcribe_session* session, [NativeTypeName("struct transcribe_stream_update *")] transcribe_stream_update* update);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_stream_reset([NativeTypeName("struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("enum transcribe_stream_state")]
    public static extern transcribe_stream_state transcribe_stream_get_state([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_stream_revision([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_stream_n_committed_segments([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_stream_n_committed_words([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_stream_n_committed_tokens([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_stream_last_status([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_tokenize([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const char *")] sbyte* text, [NativeTypeName("int32_t *")] int* tokens, [NativeTypeName("size_t")] nuint n_max);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_timings_init([NativeTypeName("struct transcribe_timings *")] transcribe_timings* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_get_timings([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, [NativeTypeName("struct transcribe_timings *")] transcribe_timings* out_timings);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_print_timings([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_reset_timings([NativeTypeName("struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_full_text([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_raw_text([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_timestamp_kind transcribe_returned_timestamp_kind([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_n_segments([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_n_words([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_n_tokens([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_detected_language([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_segment_init([NativeTypeName("struct transcribe_segment *")] transcribe_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_word_init([NativeTypeName("struct transcribe_word *")] transcribe_word* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_token_init([NativeTypeName("struct transcribe_token *")] transcribe_token* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_get_segment([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, [NativeTypeName("struct transcribe_segment *")] transcribe_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_get_word([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, [NativeTypeName("struct transcribe_word *")] transcribe_word* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_get_token([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, [NativeTypeName("struct transcribe_token *")] transcribe_token* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_speaker_segment_init([NativeTypeName("struct transcribe_speaker_segment *")] transcribe_speaker_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_n_speaker_segments([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_get_speaker_segment([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, [NativeTypeName("struct transcribe_speaker_segment *")] transcribe_speaker_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_batch_n_results([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_batch_status([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_batch_full_text([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_batch_raw_text([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_timestamp_kind transcribe_batch_returned_timestamp_kind([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_batch_detected_language([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_batch_n_segments([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_batch_n_words([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_batch_n_tokens([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_batch_get_segment([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, int j, [NativeTypeName("struct transcribe_segment *")] transcribe_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_batch_get_word([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, int j, [NativeTypeName("struct transcribe_word *")] transcribe_word* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_batch_get_token([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, int j, [NativeTypeName("struct transcribe_token *")] transcribe_token* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_batch_n_speaker_segments([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_batch_get_speaker_segment([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, int j, [NativeTypeName("struct transcribe_speaker_segment *")] transcribe_speaker_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_batch_get_timings([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, [NativeTypeName("struct transcribe_timings *")] transcribe_timings* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_info_init([NativeTypeName("struct transcribe_diarize_info *")] transcribe_diarize_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_session_params_init([NativeTypeName("struct transcribe_diarize_session_params *")] transcribe_diarize_session_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_params_init([NativeTypeName("struct transcribe_diarize_params *")] transcribe_diarize_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_result_init([NativeTypeName("struct transcribe_diarize_result *")] transcribe_diarize_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_get_info([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("struct transcribe_diarize_info *")] transcribe_diarize_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_session_init([NativeTypeName("struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const struct transcribe_diarize_session_params *")] transcribe_diarize_session_params* @params, [NativeTypeName("struct transcribe_diarize_session **")] transcribe_diarize_session** out_session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_session_free([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_set_abort_callback([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session, [NativeTypeName("transcribe_abort_callback")] delegate* unmanaged[Cdecl]<void*, byte> cb, void* user_data);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_run([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples, [NativeTypeName("const struct transcribe_diarize_params *")] transcribe_diarize_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_stream_begin([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session, [NativeTypeName("const struct transcribe_diarize_params *")] transcribe_diarize_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_stream_feed([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_stream_flush([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_diarize_stream_reset([NativeTypeName("struct transcribe_diarize_session *")] transcribe_diarize_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_get_result([NativeTypeName("const struct transcribe_diarize_session *")] transcribe_diarize_session* session, [NativeTypeName("struct transcribe_diarize_result *")] transcribe_diarize_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_diarize_n_segments([NativeTypeName("const struct transcribe_diarize_session *")] transcribe_diarize_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_get_segment([NativeTypeName("const struct transcribe_diarize_session *")] transcribe_diarize_session* session, int i, [NativeTypeName("struct transcribe_speaker_segment *")] transcribe_speaker_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_diarize_get_timings([NativeTypeName("const struct transcribe_diarize_session *")] transcribe_diarize_session* session, [NativeTypeName("struct transcribe_timings *")] transcribe_timings* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_info_init([NativeTypeName("struct transcribe_langid_info *")] transcribe_langid_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_session_params_init([NativeTypeName("struct transcribe_langid_session_params *")] transcribe_langid_session_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_params_init([NativeTypeName("struct transcribe_langid_params *")] transcribe_langid_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_result_init([NativeTypeName("struct transcribe_langid_result *")] transcribe_langid_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_candidate_init([NativeTypeName("struct transcribe_langid_candidate *")] transcribe_langid_candidate* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_langid_get_info([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("struct transcribe_langid_info *")] transcribe_langid_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_langid_label_code([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("int32_t")] int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const char *")]
    public static extern sbyte* transcribe_langid_label_name([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("int32_t")] int i);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("int32_t")]
    public static extern int transcribe_langid_label_index([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const char *")] sbyte* code_or_alias);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_langid_session_init([NativeTypeName("struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const struct transcribe_langid_session_params *")] transcribe_langid_session_params* @params, [NativeTypeName("struct transcribe_langid_session **")] transcribe_langid_session** out_session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_session_free([NativeTypeName("struct transcribe_langid_session *")] transcribe_langid_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_langid_set_abort_callback([NativeTypeName("struct transcribe_langid_session *")] transcribe_langid_session* session, [NativeTypeName("transcribe_abort_callback")] delegate* unmanaged[Cdecl]<void*, byte> cb, void* user_data);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_langid_run([NativeTypeName("struct transcribe_langid_session *")] transcribe_langid_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples, [NativeTypeName("const struct transcribe_langid_params *")] transcribe_langid_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_langid_get_result([NativeTypeName("const struct transcribe_langid_session *")] transcribe_langid_session* session, [NativeTypeName("struct transcribe_langid_result *")] transcribe_langid_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_langid_get_candidate([NativeTypeName("const struct transcribe_langid_session *")] transcribe_langid_session* session, int i, [NativeTypeName("struct transcribe_langid_candidate *")] transcribe_langid_candidate* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_langid_get_timings([NativeTypeName("const struct transcribe_langid_session *")] transcribe_langid_session* session, [NativeTypeName("struct transcribe_timings *")] transcribe_timings* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_moonshine_streaming_stream_ext_init([NativeTypeName("struct transcribe_moonshine_streaming_stream_ext *")] transcribe_moonshine_streaming_stream_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_nemotron3_diar_diarize_ext_init([NativeTypeName("struct transcribe_nemotron3_diar_diarize_ext *")] transcribe_nemotron3_diar_diarize_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_parakeet_stream_ext_init([NativeTypeName("struct transcribe_parakeet_stream_ext *")] transcribe_parakeet_stream_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_parakeet_buffered_stream_ext_init([NativeTypeName("struct transcribe_parakeet_buffered_stream_ext *")] transcribe_parakeet_buffered_stream_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_sortformer_diarize_ext_init([NativeTypeName("struct transcribe_sortformer_diarize_ext *")] transcribe_sortformer_diarize_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_info_init([NativeTypeName("struct transcribe_turn_info *")] transcribe_turn_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_session_params_init([NativeTypeName("struct transcribe_turn_session_params *")] transcribe_turn_session_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_params_init([NativeTypeName("struct transcribe_turn_params *")] transcribe_turn_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_result_init([NativeTypeName("struct transcribe_turn_result *")] transcribe_turn_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_get_info([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("struct transcribe_turn_info *")] transcribe_turn_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_session_init([NativeTypeName("struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const struct transcribe_turn_session_params *")] transcribe_turn_session_params* @params, [NativeTypeName("struct transcribe_turn_session **")] transcribe_turn_session** out_session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_session_free([NativeTypeName("struct transcribe_turn_session *")] transcribe_turn_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_set_abort_callback([NativeTypeName("struct transcribe_turn_session *")] transcribe_turn_session* session, [NativeTypeName("transcribe_abort_callback")] delegate* unmanaged[Cdecl]<void*, byte> cb, void* user_data);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_run([NativeTypeName("struct transcribe_turn_session *")] transcribe_turn_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples, [NativeTypeName("const struct transcribe_turn_params *")] transcribe_turn_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_stream_feed([NativeTypeName("struct transcribe_turn_session *")] transcribe_turn_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_stream_feed_batch([NativeTypeName("struct transcribe_turn_session *const *")] transcribe_turn_session** sessions, [NativeTypeName("const float *const *")] float** pcm, [NativeTypeName("const int *")] int* n_samples, int n);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_stream_flush([NativeTypeName("struct transcribe_turn_session *")] transcribe_turn_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_turn_stream_reset([NativeTypeName("struct transcribe_turn_session *")] transcribe_turn_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_get_result([NativeTypeName("const struct transcribe_turn_session *")] transcribe_turn_session* session, [NativeTypeName("struct transcribe_turn_result *")] transcribe_turn_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const float *")]
    public static extern float* transcribe_turn_probs([NativeTypeName("const struct transcribe_turn_session *")] transcribe_turn_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const float *")]
    public static extern float* transcribe_turn_speech_probs([NativeTypeName("const struct transcribe_turn_session *")] transcribe_turn_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_turn_get_timings([NativeTypeName("const struct transcribe_turn_session *")] transcribe_turn_session* session, [NativeTypeName("struct transcribe_timings *")] transcribe_timings* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_info_init([NativeTypeName("struct transcribe_vad_info *")] transcribe_vad_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_session_params_init([NativeTypeName("struct transcribe_vad_session_params *")] transcribe_vad_session_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_params_init([NativeTypeName("struct transcribe_vad_params *")] transcribe_vad_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_result_init([NativeTypeName("struct transcribe_vad_result *")] transcribe_vad_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_segment_init([NativeTypeName("struct transcribe_vad_segment *")] transcribe_vad_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_get_info([NativeTypeName("const struct transcribe_model *")] transcribe_model* model, [NativeTypeName("struct transcribe_vad_info *")] transcribe_vad_info* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_session_init([NativeTypeName("struct transcribe_model *")] transcribe_model* model, [NativeTypeName("const struct transcribe_vad_session_params *")] transcribe_vad_session_params* @params, [NativeTypeName("struct transcribe_vad_session **")] transcribe_vad_session** out_session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_session_free([NativeTypeName("struct transcribe_vad_session *")] transcribe_vad_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_set_abort_callback([NativeTypeName("struct transcribe_vad_session *")] transcribe_vad_session* session, [NativeTypeName("transcribe_abort_callback")] delegate* unmanaged[Cdecl]<void*, byte> cb, void* user_data);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_run([NativeTypeName("struct transcribe_vad_session *")] transcribe_vad_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples, [NativeTypeName("const struct transcribe_vad_params *")] transcribe_vad_params* @params);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_stream_feed([NativeTypeName("struct transcribe_vad_session *")] transcribe_vad_session* session, [NativeTypeName("const float *")] float* pcm, int n_samples);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_stream_flush([NativeTypeName("struct transcribe_vad_session *")] transcribe_vad_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_vad_stream_reset([NativeTypeName("struct transcribe_vad_session *")] transcribe_vad_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_get_result([NativeTypeName("const struct transcribe_vad_session *")] transcribe_vad_session* session, [NativeTypeName("struct transcribe_vad_result *")] transcribe_vad_result* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: NativeTypeName("const float *")]
    public static extern float* transcribe_vad_probs([NativeTypeName("const struct transcribe_vad_session *")] transcribe_vad_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_get_segment([NativeTypeName("const struct transcribe_vad_session *")] transcribe_vad_session* session, int i, [NativeTypeName("struct transcribe_vad_segment *")] transcribe_vad_segment* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_vad_get_timings([NativeTypeName("const struct transcribe_vad_session *")] transcribe_vad_session* session, [NativeTypeName("struct transcribe_timings *")] transcribe_timings* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_voxtral_realtime_stream_ext_init([NativeTypeName("struct transcribe_voxtral_realtime_stream_ext *")] transcribe_voxtral_realtime_stream_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_whisper_run_ext_init([NativeTypeName("struct transcribe_whisper_run_ext *")] transcribe_whisper_run_ext* ext);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void transcribe_whisper_chunk_trace_init([NativeTypeName("struct transcribe_whisper_chunk_trace *")] transcribe_whisper_chunk_trace* @out);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int transcribe_get_whisper_chunk_count([NativeTypeName("const struct transcribe_session *")] transcribe_session* session);

    [DllImport("transcribe", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern transcribe_status transcribe_get_whisper_chunk_trace([NativeTypeName("const struct transcribe_session *")] transcribe_session* session, int i, [NativeTypeName("struct transcribe_whisper_chunk_trace *")] transcribe_whisper_chunk_trace* out_trace);

    [NativeTypeName("#define TRANSCRIBE_VERSION_MAJOR 0")]
    public const int TRANSCRIBE_VERSION_MAJOR = 0;

    [NativeTypeName("#define TRANSCRIBE_VERSION_MINOR 6")]
    public const int TRANSCRIBE_VERSION_MINOR = 6;

    [NativeTypeName("#define TRANSCRIBE_VERSION_PATCH 0")]
    public const int TRANSCRIBE_VERSION_PATCH = 0;

    [NativeTypeName("#define TRANSCRIBE_VERSION TRANSCRIBE_VERSION_STRINGIZE(TRANSCRIBE_VERSION_MAJOR)                                       \\\n    \".\" TRANSCRIBE_VERSION_STRINGIZE(TRANSCRIBE_VERSION_MINOR) \".\" TRANSCRIBE_VERSION_STRINGIZE( \\\n        TRANSCRIBE_VERSION_PATCH)")]
    public static ReadOnlySpan<byte> TRANSCRIBE_VERSION => "0.6.0"u8;

    [NativeTypeName("#define TRANSCRIBE_VERSION_NUMBER (TRANSCRIBE_VERSION_MAJOR * 10000 + TRANSCRIBE_VERSION_MINOR * 100 + TRANSCRIBE_VERSION_PATCH)")]
    public const int TRANSCRIBE_VERSION_NUMBER = (0 * 10000 + 6 * 100 + 0);

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_CPU 0x00000001u")]
    public const uint TRANSCRIBE_BACKEND_MASK_CPU = 0x00000001U;

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_METAL 0x00000002u")]
    public const uint TRANSCRIBE_BACKEND_MASK_METAL = 0x00000002U;

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_VULKAN 0x00000004u")]
    public const uint TRANSCRIBE_BACKEND_MASK_VULKAN = 0x00000004U;

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_CUDA 0x00000008u")]
    public const uint TRANSCRIBE_BACKEND_MASK_CUDA = 0x00000008U;

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_ROCM 0x00000010u")]
    public const uint TRANSCRIBE_BACKEND_MASK_ROCM = 0x00000010U;

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_OTHER 0x80000000u")]
    public const uint TRANSCRIBE_BACKEND_MASK_OTHER = 0x80000000U;

    [NativeTypeName("#define TRANSCRIBE_BACKEND_MASK_ALL 0xFFFFFFFFu")]
    public const uint TRANSCRIBE_BACKEND_MASK_ALL = 0xFFFFFFFFU;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_MOONSHINE_STREAMING_STREAM 0x5453534Du")]
    public const uint TRANSCRIBE_EXT_KIND_MOONSHINE_STREAMING_STREAM = 0x5453534DU;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_NEMOTRON3_DIAR_DIARIZE 0x4444334Eu")]
    public const uint TRANSCRIBE_EXT_KIND_NEMOTRON3_DIAR_DIARIZE = 0x4444334EU;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_PARAKEET_STREAM 0x54534B50u")]
    public const uint TRANSCRIBE_EXT_KIND_PARAKEET_STREAM = 0x54534B50U;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_PARAKEET_BUFFERED_STREAM 0x53424B50u")]
    public const uint TRANSCRIBE_EXT_KIND_PARAKEET_BUFFERED_STREAM = 0x53424B50U;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_SORTFORMER_DIARIZE 0x52444653u")]
    public const uint TRANSCRIBE_EXT_KIND_SORTFORMER_DIARIZE = 0x52444653U;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_VOXTRAL_REALTIME_STREAM 0x54535256u")]
    public const uint TRANSCRIBE_EXT_KIND_VOXTRAL_REALTIME_STREAM = 0x54535256U;

    [NativeTypeName("#define TRANSCRIBE_EXT_KIND_WHISPER_RUN 0x4E524857u")]
    public const uint TRANSCRIBE_EXT_KIND_WHISPER_RUN = 0x4E524857U;

    [NativeTypeName("#define TRANSCRIBE_WHISPER_THOLD_DISABLED ((float) INFINITY)")]
    public static readonly float TRANSCRIBE_WHISPER_THOLD_DISABLED = float.PositiveInfinity;

    [NativeTypeName("#define TRANSCRIBE_WHISPER_LOGPROB_DISABLED ((float) -INFINITY)")]
    public static readonly float TRANSCRIBE_WHISPER_LOGPROB_DISABLED = float.NegativeInfinity;
}

/// <summary>Defines the type of a member as it was used in the native signature.</summary>
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false, Inherited = true)]
[Conditional("DEBUG")]
internal sealed partial class NativeTypeNameAttribute : Attribute
{
    private readonly string _name;

    /// <summary>Initializes a new instance of the <see cref="NativeTypeNameAttribute" /> class.</summary>
    /// <param name="name">The name of the type that was used in the native signature.</param>
    public NativeTypeNameAttribute(string name)
    {
        _name = name;
    }

    /// <summary>Gets the name of the type that was used in the native signature.</summary>
    public string Name => _name;
}

/// <summary>Defines the annotation found in a native declaration.</summary>
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = true, Inherited = false)]
[Conditional("DEBUG")]
internal sealed partial class NativeAnnotationAttribute : Attribute
{
    private readonly string _annotation;

    /// <summary>Initializes a new instance of the <see cref="NativeAnnotationAttribute" /> class.</summary>
    /// <param name="annotation">The annotation that was used in the native declaration.</param>
    public NativeAnnotationAttribute(string annotation)
    {
        _annotation = annotation;
    }

    /// <summary>Gets the annotation that was used in the native declaration.</summary>
    public string Annotation => _annotation;
}
