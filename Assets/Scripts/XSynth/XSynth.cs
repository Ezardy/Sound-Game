using System;
using System.Runtime.InteropServices;

namespace Aniki.XSynth {
	internal static class XSynth {
#region Constants
		public const uint XSYNTH_VERSION = 0x302;
		public const ushort XSYNTH_AUDIO_EVENT_NOTEON = 0;
		public const ushort XSYNTH_AUDIO_EVENT_NOTEOFF = 1;
		public const ushort XSYNTH_AUDIO_EVENT_ALLNOTESOFF = 2;
		public const ushort XSYNTH_AUDIO_EVENT_ALLNOTESKILLED = 3;
		public const ushort XSYNTH_AUDIO_EVENT_RESETCONTROL = 4;
		public const ushort XSYNTH_AUDIO_EVENT_CONTROL = 5;
		public const ushort XSYNTH_AUDIO_EVENT_PROGRAMCHANGE = 6;
		public const ushort XSYNTH_AUDIO_EVENT_PITCH = 7;
		public const ushort XSYNTH_AUDIO_EVENT_FINETUNE = 8;
		public const ushort XSYNTH_AUDIO_EVENT_COARSETUNE = 9;
		public const ushort XSYNTH_CONFIG_SETLAYERS = 0;
		public const ushort XSYNTH_CONFIG_SETPERCUSSIONMODE = 1;
		public const ushort XSYNTH_AUDIO_CHANNELS_MONO = 1;
		public const ushort XSYNTH_AUDIO_CHANNELS_STEREO = 2;
		public const ushort XSYNTH_INTERPOLATION_NEAREST = 0;
		public const ushort XSYNTH_INTERPOLATION_LINEAR = 1;
		public const byte XSYNTH_ENVELOPE_CURVE_LINEAR = 0;
		public const byte XSYNTH_ENVELOPE_CURVE_EXPONENTIAL = 1;
#endregion
#region Structures
		/**
		 * Parameters of the output audio
		 * - sample_rate: Audio sample rate
		 * - audio_channels: Number of audio channels
		 *         Supported: XSYNTH_AUDIO_CHANNELS_MONO (mono),
		 *                    XSYNTH_AUDIO_CHANNELS_STEREO (stereo)
		 */
		
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_StreamParams {
			public uint		sample_rate;
			public ushort	audio_channels;
		}

		/**
		 * Options regarding which parts of the ChannelGroup should be multithreaded.
		 * - channel: Render the MIDI channels parallel in a threadpool with the
		 *         specified thread count.
		 * - key: Render the individisual keys of each channel parallel in a threadpool
		 *         with the specified thread count.
		 *
		 * The following apply for all the values:
		 * - A value of -1 means no multithreading.
		 * - A value of 0 means that the thread count will be determined automatically.
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_ParallelismOptions {
			public int	channel;
			public int	key;
		}

		/**
		 * Options for initializing a ChannelGroup
		 * - stream_params: Output parameters (see XSynth_StreamParams)
		 * - channels: Number of MIDI channels. If this is set to 16 (MIDI standard),
		 *         then channel 10 will be configured for percussion.
		 * - fade_out_killing: If set to true, the voices killed due to the voice limit
		 *         will fade out. If set to false, they will be killed immediately,
		 *         usually causing clicking but improving performance.
		 * - parallelism: Options about the instance's parallelism
		 *         (see XSynth_ParallelismOptions)
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_GroupOptions {
			public XSynth_StreamParams			stream_params;
			public uint							channels;
			public bool							fade_out_killing;
			public XSynth_ParallelismOptions	parallelism;
		};

		/**
		 * Handle of an internal ChannelGroup instance in XSynth.
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_ChannelGroup {
			public IntPtr	group;
		}

		/**
		 * Handle of an internal Soundfont object in XSynth.
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_Soundfont {
			public IntPtr	soundfont;
		}

		/**
		 * A helper struct to specify a range of bytes.
		 * - start: The start of the range
		 * - end: The end of the range
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_ByteRange {
			public byte	start;
			public byte	end;
		}

		/**
		 * Options for initializing the XSynth Realtime module
		 * - channels: Number of MIDI channels. If this is set to 16 (MIDI standard),
		 *         then channel 10 will be configured for percussion.
		 * - multithreading: Render the individisual keys of each channel parallel in a
		 *         threadpool with the specified thread count. A value of -1 means no
		 *         multithreading, while a value of 0 means that the thread count will
		 *         be determined automatically.
		 * - fade_out_killing: If set to true, the voices killed due to the voice limit
		 *         will fade out. If set to false, they will be killed immediately,
		 *         usually causing clicking but improving performance.
		 * - render_window_ms: The length of the buffer reader in ms
		 * - ignore_range: A range of velocities that will not be played
		 *         (see XSynth_ByteRange)
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_RealtimeConfig {
			public uint				channels;
			public int				multithreading;
			public bool				fade_out_killing;
			public double			render_window_ms;
			public XSynth_ByteRange	ignore_range;
		};

		/**
		 * Handle of an internal RealtimeSynth instance in XSynth.
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_RealtimeSynth {
			public IntPtr	synth;
		}

		/**
		 * A struct that holds all the statistics the realtime module can
		 * provide.
		 * - voice_count: The amount of active voices
		 * - buffer: Number of samples requested in the last read
		 * - render_time: Percentage of the renderer load
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_RealtimeStats {
			public ulong	voice_count;
			public long		buffer;
			public double	render_time;
		}

		/**
		 * Options for the curves of a specific envelope.
		 * - attack_curve: Controls the type of curve of the attack envelope stage.
		 *         See below for available options.
		 * - decay_curve: Controls the type of curve of the decay envelope stage.
		 *         See below for available options.
		 * - release_curve: Controls the type of curve of the release envelope stage.
		 *         See below for available options.
		 *
		 * Available options:
		 * - XSYNTH_ENVELOPE_CURVE_LINEAR: Apply a linear curve to the envelope stage.
		 *         This option is supported by the attack, decay and release stages.
		 * - XSYNTH_ENVELOPE_CURVE_EXPONENTIAL: Apply an exponential curve to the
		 *         envelope stage. The decay and release stages will use a concave
		 *         curve, while the attack stage will use a convex curve.
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_EnvelopeOptions {
			public byte	attack_curve;
			public byte	decay_curve;
			public byte	release_curve;
		}

		/**
		 * Options for loading a new XSynth sample soundfont.
		 * - stream_params: Output parameters (see XSynth_StreamParams)
		 * - bank: The bank number (0-128) to extract and use from the soundfont
		 *         A value of -1 means to use all available banks (bank 0 for SFZ)
		 * - preset: The preset number (0-127) to extract and use from the soundfont
		 *         A value of -1 means to use all available presets (preset 0 for SFZ)
		 * - vol_envelope_options: Configures the volume envelope curves in dB units.
		 *         (see XSynth_EnvelopeOptions)
		 * - use_effects: Whether or not to apply audio effects to the soundfont. Currently
		 *         only affecting the use of the cutoff filter. Setting to false may
		 *         improve performance slightly.
		 * - interpolator: The type of interpolator to use for the new soundfont
		 *         Available values: INTERPOLATION_NEAREST (Nearest Neighbor interpolation),
		 *                           INTERPOLATION_LINEAR (Linear interpolation)
		 */
		[StructLayout(LayoutKind.Sequential)]
		internal struct XSynth_SoundfontOptions {
			public XSynth_StreamParams		stream_params;
			public short					bank;
			public short					preset;
			public XSynth_EnvelopeOptions	vol_envelope_options;
			public bool						use_effects;
			public ushort					interpolator;
		}
#endregion
#region Functions
		/**
		 * Returns the version of XSynth
		 *
		 * --Returns--
		 * The XSynth version. For example, 0x010102 (hex), would be version 1.1.2
		 */
		[DllImport("xsynth")]
		internal static extern uint	XSynth_GetVersion();

		/**
		 * Generates the default values for the XSynth_StreamParams struct
		 * Default values are:
		 * - sample_rate = 44.1kHz
		 * - audio_channels = XSYNTH_AUDIO_CHANNELS_STEREO
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_StreamParams	XSynth_GenDefault_StreamParams();

		/**
		 * Generates the default values for the XSynth_ParallelismOptions struct
		 * Default values are:
		 * - channel: 0
		 * - key: 0
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_ParallelismOptions	XSynth_GenDefault_ParallelismOptions();

		/**
		 * Generates the default values for the XSynth_GroupOptions struct
		 * Default values are:
		 * - stream_params: Defaults for the XSynth_StreamParams struct
		 * - channels: 16
		 * - fade_out_killing: True
		 * - parallelism: Defaults for the XSynth_ParallelismOptions struct
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_GroupOptions	XSynth_GenDefault_GroupOptions();

		/**
		 * Creates a new ChannelGroup. A ChannelGroup represents a MIDI synthesizer
		 * within XSynth. It manages multiple MIDI channels at once.
		 *
		 * --Parameters--
		 * - options: The XSynth_GroupOptions struct which holds all the necessary
		 *         initialization settings for the channel group. A default configuration
		 *         can be generated using the XSynth_GenDefault_GroupOptions function.
		 *
		 * --Returns--
		 * This function will return the handle of the created channel group. This will
		 * be necessary to use other XSynth_ChannelGroup_* functions, as they are specific
		 * to each group.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_ChannelGroup	XSynth_ChannelGroup_Create(XSynth_GroupOptions options);

		/**
		 * Creates a new ChannelGroup. A ChannelGroup represents a MIDI synthesizer
		 * within XSynth. It manages multiple MIDI channels at once.
		 *
		 * --Parameters--
		 * - sample_rate: Audio sample rate
		 * - audio_channels: Number of audio channels Supported: XSYNTH_AUDIO_CHANNELS_MONO (mono),
		 *         XSYNTH_AUDIO_CHANNELS_STEREO (stereo)
		 * - channels: Number of MIDI channels. If this is set to 16 (MIDI standard),
		 *         then channel 10 will be configured for percussion.
		 * - fade_out_killing: If set to true, the voices killed due to the voice limit
		 *         will fade out. If set to false, they will be killed immediately,
		 *         usually causing clicking but improving performance.
		 * - channel: Render the MIDI channels parallel in a threadpool with the
		 *         specified thread count.
		 * - key: Render the individisual keys of each channel parallel in a threadpool
		 *         with the specified thread count.
		 *
		 * --Returns--
		 * This function will return the handle of the created channel group. This will
		 * be necessary to use other XSynth_ChannelGroup_* functions, as they are specific
		 * to each group.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_ChannelGroup XSynth_ChannelGroup_Create_Raw(uint sample_rate,
																ushort audio_channels,
																uint channels,
																bool fade_out_killing,
																int channel,
																int key);

		/**
		 * Sends an audio event to a specific channel of the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 * - channel: The number of the MIDI channel to send the event to
		 *         (MIDI channel 1 is 0)
		 * - event: The type of event to be sent (see below for available options)
		 * - params: Parameters for the event
		 *
		 * --Events--
		 * - XSYNTH_AUDIO_EVENT_NOTEON: A MIDI note on event,
		 *         params: LOBYTE = key number (0-127), HIBYTE = velocity (0-127)
		 * - XSYNTH_AUDIO_EVENT_NOTEOFF: A MIDI note on event
		 *         params: Key number (0-127)
		 * - XSYNTH_AUDIO_EVENT_ALLNOTESOFF: Release all notes (No parameters)
		 * - XSYNTH_AUDIO_EVENT_ALLNOTESKILLED: Kill all notes (No parameters)
		 * - XSYNTH_AUDIO_EVENT_RESETCONTROL: Reset all control change data (No parameters)
		 * - XSYNTH_AUDIO_EVENT_CONTROL: A MIDI control change event
		 *         params: LOBYTE = controller number, HIBYTE = controller value
		 * - XSYNTH_AUDIO_EVENT_PROGRAMCHANGE: A MIDI program change event
		 *         params: preset number
		 * - XSYNTH_AUDIO_EVENT_PITCH: Changes the pitch wheel position
		 *         params: pitch wheel position (0-16383, 8192=normal/middle)
		 * - XSYNTH_AUDIO_EVENT_FINETUNE: Changes the fine tuning
		 *         params: fine tune value in cents (0-8192, 4096=normal/middle)
		 * - XSYNTH_AUDIO_EVENT_COARSETUNE: Changes the coarse tuning
		 *         params: coarse tune value in semitones (0-128, 64=normal/middle)
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_SendAudioEvent(XSynth_ChannelGroup handle,
																		uint channel,
																		ushort _event,
																		ushort _params);

		/**
		 * Sends an audio event to all channels of the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 * - event: The type of MIDI event sent (see XSynth_ChannelGroup_SendAudioEvent
		 *         for available options)
		 * - params: Parameters for the event
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_SendAudioEventAll(XSynth_ChannelGroup handle,
																			ushort _event,
																			ushort _params);

		/**
		 * Sends a config event to a specific channel of the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 * - channel: The number of the MIDI channel to send the event to
		 *         (MIDI channel 1 is 0)
		 * - event: The type of config event to be sent (see below for available options)
		 * - params: Parameters for the event
		 *
		 * --Events--
		 * - XSYNTH_CONFIG_SETLAYERS: Sets the layer count for the channel.
		 *         params: The layer limit (0 = no limit, 1-.. = limit)
		 * - XSYNTH_CONFIG_SETPERCUSSIONMODE: Controls whether the channel will be
		 *         standard or percussion.
		 *         params: 1 = set the channel to only use percussion patches,
		 *                 0 = set the channel to use standard patches
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_SendConfigEvent(XSynth_ChannelGroup handle,
																			uint channel,
																			ushort _event,
																			uint _params);

		/**
		 * Sends a config event to all channels of the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 * - event: The type of config event to be sent (see
		 *         XSynth_ChannelGroup_SendConfigEvent for available options)
		 * - params: Parameters for the event
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_SendConfigEventAll(XSynth_ChannelGroup handle,
																			ushort _event,
																			uint _params);

		/**
		 * Sets a list of soundfonts to be used in the desired channel group. To load
		 * a new soundfont, see the XSynth_Soundfont_LoadNew function.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 * - sf_ids: Pointer to an array of soundfont handles (XSynth_Soundfont*)
		 * - count: The length of the above array
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_SetSoundfonts(XSynth_ChannelGroup handle,
																		IntPtr sf_ids,
																		ulong count);

		/**
		 * Removes all the soundfonts used in the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 */
		[DllImport("xsynth")]
		internal static extern void XSynth_ChannelGroup_ClearSoundfonts(XSynth_ChannelGroup handle);

		/**
		 * Reads audio samples from the desired channel group. The amount of samples
		 * determines the time of the current active MIDI events. For example if we
		 * send a note on event and read 44100 samples (with a 44.1kHz sample rate),
		 * then the note will be audible for 1 second. If after reading those samples
		 * we send a note off event for the same key, then on the next read the key
		 * will be released. If we don't, then the note will keep playing.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 * - buffer: Pointer to a mutable buffer to receive the audio samples. Each
		 *         item of the buffer should correspond to an audio sample of type
		 *         32bit float.
		 * - length: Number of samples to read in the buffer
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_ReadSamples(XSynth_ChannelGroup handle,
																	IntPtr buffer,
																	ulong length);

		/**
		 * Returns the active voice count of the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 *
		 * --Returns--
		 * The active voice count as a 64bit unsigned integer
		 */
		[DllImport("xsynth")]
		internal static extern ulong	XSynth_ChannelGroup_VoiceCount(XSynth_ChannelGroup handle);

		/**
		 * Returns the audio stream parameters of the desired channel group as an
		 * XSynth_StreamParams struct. This may be useful when loading a new soundfont
		 * which is meant to be used in that channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 *
		 * --Returns--
		 * This function returns an XSynth_StreamParams struct.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_StreamParams	XSynth_ChannelGroup_GetStreamParams(XSynth_ChannelGroup handle);

		/**
		 * Drops the desired channel group.
		 *
		 * --Parameters--
		 * - handle: The handle of the channel group instance
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_ChannelGroup_Drop(XSynth_ChannelGroup handle);

		/**
		 * Generates the default values for the XSynth_RealtimeConfig struct
		 * Default values are:
		 * - channels: 16
		 * - multithreading: -1
		 * - fade_out_killing: False
		 * - render_window_ms: 10.0ms
		 * - ignore_range: 0->0 (Nothing ignored)
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_RealtimeConfig	XSynth_GenDefault_RealtimeConfig();

		/**
		 * Initializes the XSynth Realtime module with the given configuration.
		 *
		 * --Parameters--
		 * - config: The initialization configuration (XSynth_RealtimeConfig struct)
		 *
		 * --Returns--
		 * This function will return the handle of the created realtime synthesizer.
		 * This will be necessary to use other XSynth_Realtime_* functions, for the
		 * specific synthesizer instance.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_RealtimeSynth	XSynth_Realtime_Create(XSynth_RealtimeConfig config);

		/**
		 * Sends an audio event to a specific channel of the desired realtime synth instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - channel: The number of the MIDI channel to send the event to
		 *         (MIDI channel 1 is 0)
		 * - event: The type of MIDI event sent (see XSynth_ChannelGroup_SendAudioEvent
		 *         for available options)
		 * - params: Parameters for the event
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SendAudioEvent(XSynth_RealtimeSynth handle,
																	uint channel,
																	ushort _event,
																	ushort _params);

		/**
		 * Sends an audio event to all channels of the desired realtime synth instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - event: The type of MIDI event sent (see XSynth_ChannelGroup_SendAudioEvent
		 *         for available options)
		 * - params: Parameters for the event
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SendAudioEventAll(XSynth_RealtimeSynth handle,
																		ushort _event,
																		ushort _params);

		/**
		 * Sends a config event to a specific channel of the desired realtime synth
		 * instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - channel: The number of the MIDI channel to send the event to
		 *         (MIDI channel 1 is 0)
		 * - event: The type of config event to be sent (see
		 *         XSynth_ChannelGroup_SendConfigEvent for available options)
		 * - params: Parameters for the event
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SendConfigEvent(XSynth_RealtimeSynth handle,
																	uint channel,
																	ushort _event,
																	uint _params);

		/**
		 * Sends a config event to all channels of the desired realtime synth instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - event: The type of config event to be sent (see
		 *         XSynth_ChannelGroup_SendConfigEvent for available options)
		 * - params: Parameters for the event
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SendConfigEventAll(XSynth_RealtimeSynth handle,
																		ushort _event,
																		uint _params);

		/**
		 * Sets the length of the buffer reader to the desired value in ms.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - render_window_ms: The length of the buffer reader in ms
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SetBuffer(XSynth_RealtimeSynth handle, double render_window_ms);

		/**
		 * Sets the range of velocities that will be ignored.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - ignore_range: The range. LOBYTE = start (0-127), HIBYTE = end (start-127)
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SetIgnoreRange(XSynth_RealtimeSynth handle,
																	XSynth_ByteRange ignore_range);

		/**
		 * Sets a list of soundfonts to be used in the specified realtime synth
		 * instance. To load a new soundfont, see the XSynth_Soundfont_LoadNew
		 * function.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 * - sf_ids: Pointer to an array of soundfont handles (XSynth_Soundfont const*)
		 * - count: The length of the above array
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_SetSoundfonts(XSynth_RealtimeSynth handle,
																	IntPtr sf_ids,
																	ulong count);

		/**
		 * Removes all the soundfonts used in the specified realtime synth instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_ClearSoundfonts(XSynth_RealtimeSynth handle);

		/**
		 * Returns the audio stream parameters of the specified realtime synth
		 * instance as an XSynth_StreamParams struct. This may be useful when loading
		 * a new soundfont which is meant to be used here.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 *
		 * --Returns--
		 * This function returns an XSynth_StreamParams struct.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_StreamParams	XSynth_Realtime_GetStreamParams(XSynth_RealtimeSynth handle);

		/**
		 * Returns the statistics of the specified realtime synth instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 *
		 * --Returns--
		 * This function returns the statistic as an XSynth_RealtimeStats struct.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_RealtimeStats	XSynth_Realtime_GetStats(XSynth_RealtimeSynth handle);

		/**
		 * Resets the specified realtime synth instance. Kills all active notes
		 * and resets all control change.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_Reset(XSynth_RealtimeSynth handle);

		/**
		 * Drops the specified realtime synth instance.
		 *
		 * --Parameters--
		 * - handle: The handle of the realtime synthesizer instance
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Realtime_Drop(XSynth_RealtimeSynth handle);

		/**
		 * Generates the default values for the XSynth_EnvelopeOptions struct
		 * Default values are:
		 * - attack_curve: XSYNTH_ENVELOPE_CURVE_EXPONENTIAL
		 * - decay_curve: XSYNTH_ENVELOPE_CURVE_LINEAR
		 * - release_curve: XSYNTH_ENVELOPE_CURVE_LINEAR
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_EnvelopeOptions	XSynth_GenDefault_EnvelopeOptions();

		/**
		 * Generates the default values for the XSynth_SoundfontOptions struct
		 * Default values are:
		 * - stream_params: Defaults for the XSynth_StreamParams struct
		 * - bank: -1
		 * - preset: -1
		 * - vol_envelope_options: Defaults for the XSynth_EnvelopeOptions struct
		 * - use_effects: True
		 * - interpolator: INTERPOLATION_NEAREST
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_SoundfontOptions	XSynth_GenDefault_SoundfontOptions();

		/**
		 * Loads a new XSynth sample soundfont in memory.
		 *
		 * --Parameters--
		 * - path: The path of the soundfont to be loaded
		 * - options: The soundfont initialization options
		 *         (XSynth_SoundfontOptions struct)
		 *
		 * --Returns--
		 * This function returns the handle of the loaded soundfont, which can be used
		 * to send it to a channel group or realtime synth. If the soundfont fails to
		 * load, the returned handle will contain a null pointer.
		 */
		[DllImport("xsynth")]
		internal static extern XSynth_Soundfont	XSynth_Soundfont_LoadNew([MarshalAs(UnmanagedType.LPStr)]string path,
																			XSynth_SoundfontOptions options);

		/**
		 * Frees the handle of the desired soundfont.
		 *
		 * Keep in mind that this does not free the memory the soundfont is
		 * using. To clear the used memory the soundfont has to be unloaded/
		 * replaced in the channel groups/realtime synthesizers where it was
		 * sent. The following functions can be used for this purpose:
		 * - XSynth_ChannelGroup_ClearSoundfonts
		 * - XSynth_Realtime_ClearSoundfonts
		 *
		 * To completely free the memory a soundfont is using you first need
		 * to clear its handle and then remove it from any other places it is
		 * being used.
		 *
		 * --Parameters--
		 * - handle: The handle of the soundfont
		 */
		[DllImport("xsynth")]
		internal static extern void	XSynth_Soundfont_Remove(XSynth_Soundfont handle);
#endregion

	}
}
