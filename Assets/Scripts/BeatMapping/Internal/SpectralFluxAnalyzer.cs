using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SpectralFluxAnalyzer {
	private int						numSamples = 1024;
	public int						Resolution {
		get => numSamples;
		set {
			if (value > 0 && (value & (value - 1)) == 0)
				numSamples = value;
		}
	}

	// Sensitivity multiplier to scale the average threshold.
	// In this case, if a rectified spectral flux sample is > 1.5 times the average, it is a peak
	private float					thresholdMultiplier = 1.5f;
	public float					ThresholdMultiplier {
		get => thresholdMultiplier;
		set {
			if (value >= 1.0f)
				thresholdMultiplier = value;
		}
	}

	// Number of samples to average in our window
	private int						thresholdWindowSize = 30;
	public int						ThresholdWindowSize {
		get => thresholdWindowSize;
		set {
			if (value >= 3)
				thresholdWindowSize = value;
		}
	}
	public List<SpectralFluxInfo>	spectralFluxSamples;
	public SpectralFluxInfo			LastFluxInfo {
			get {
				SpectralFluxInfo	info;
				if (spectralFluxSamples.Count > 0)
					info = spectralFluxSamples.Last();
				else
					info = null;
				return info;
			}
		}
	
	public SpectralFluxInfo			LastAnalyzedFluxInfo {
			get {
				SpectralFluxInfo	info;
				if (spectralFluxSamples.Count >= thresholdWindowSize)
					info = spectralFluxSamples[indexToProcess - 2];
				else
					info = null;
				return info;
			}
		}
	readonly float[]				curSpectrum;
	readonly float[]				prevSpectrum;
	int								indexToProcess;

	public void	Reset() {
		spectralFluxSamples.Clear();
		indexToProcess = thresholdWindowSize / 2;
	}

	public SpectralFluxAnalyzer() {
		spectralFluxSamples = new List<SpectralFluxInfo> ();

		// Start processing from middle of first window and increment by 1 from there
		indexToProcess = thresholdWindowSize / 2;

		curSpectrum = new float[numSamples];
		prevSpectrum = new float[numSamples];
	}

	public void	SetCurSpectrum(ReadOnlySpan<float> spectrum) {
		
		curSpectrum.CopyTo(prevSpectrum, 0);
		spectrum.CopyTo(curSpectrum.AsSpan());
	}
		
	public void	AnalyzeSpectrum(ReadOnlySpan<float> spectrum, float time) {
		// Set spectrum
		SetCurSpectrum(spectrum);

		// Get current spectral flux from spectrum
		SpectralFluxInfo curInfo = new()
		{
			time = time,
			spectralFlux = CalculateRectifiedSpectralFlux()
		};
		spectralFluxSamples.Add (curInfo);

		// We have enough samples to detect a peak
		if (spectralFluxSamples.Count >= thresholdWindowSize) {
			// Get Flux threshold of time window surrounding index to process
			spectralFluxSamples[indexToProcess].threshold = GetFluxThreshold(indexToProcess);

			// Only keep amp amount above threshold to allow peak filtering
			spectralFluxSamples[indexToProcess].prunedSpectralFlux = GetPrunedSpectralFlux(indexToProcess);

			// Now that we are processed at n, n-1 has neighbors (n-2, n) to determine peak
			int indexToDetectPeak = indexToProcess - 1;

			spectralFluxSamples [indexToDetectPeak].isPeak = IsPeak(indexToDetectPeak);
			indexToProcess++;
		}
		else
			Debug.LogFormat("Not ready yet.  At spectral flux sample size of {0} growing to {1}", spectralFluxSamples.Count, thresholdWindowSize);
	}

	float	CalculateRectifiedSpectralFlux() {
		float sum = 0f;

		// Aggregate positive changes in spectrum data
		for (int i = 0; i < numSamples; i++)
			sum += Mathf.Max (0f, curSpectrum [i] - prevSpectrum [i]);
		return sum;
	}

	float	GetFluxThreshold(int spectralFluxIndex) {
		// How many samples in the past and future we include in our average
		int windowStartIndex = Mathf.Max (0, spectralFluxIndex - thresholdWindowSize / 2);
		int windowEndIndex = Mathf.Min (spectralFluxSamples.Count - 1, spectralFluxIndex + thresholdWindowSize / 2);
		
		// Add up our spectral flux over the window
		float sum = 0f;
		for (int i = windowStartIndex; i < windowEndIndex; i++) {
			sum += spectralFluxSamples [i].spectralFlux;
		}

		// Return the average multiplied by our sensitivity multiplier
		return sum / (windowEndIndex - windowStartIndex);
	}

	float	GetPrunedSpectralFlux(int spectralFluxIndex) {
		return Mathf.Max (0f, spectralFluxSamples [spectralFluxIndex].spectralFlux - spectralFluxSamples[spectralFluxIndex].threshold * thresholdMultiplier);
	}

	bool	IsPeak(int spectralFluxIndex) {
		return spectralFluxSamples [spectralFluxIndex].prunedSpectralFlux > spectralFluxSamples [spectralFluxIndex + 1].prunedSpectralFlux &&
			spectralFluxSamples [spectralFluxIndex].prunedSpectralFlux > spectralFluxSamples [spectralFluxIndex - 1].prunedSpectralFlux;
	}

	void	LogSample(int indexToLog) {
		int windowStart = Mathf.Max (0, indexToLog - thresholdWindowSize / 2);
		int windowEnd = Mathf.Min (spectralFluxSamples.Count - 1, indexToLog + thresholdWindowSize / 2);
		Debug.LogFormat (
			"Peak detected at song time {0} with pruned flux of {1} ({2} over thresh of {3}).\n" +
			"Thresh calculated on time window of {4}-{5} ({6} seconds) containing {7} samples.",
			spectralFluxSamples [indexToLog].time,
			spectralFluxSamples [indexToLog].prunedSpectralFlux,
			spectralFluxSamples [indexToLog].spectralFlux,
			spectralFluxSamples [indexToLog].threshold * thresholdMultiplier,
			spectralFluxSamples [windowStart].time,
			spectralFluxSamples [windowEnd].time,
			spectralFluxSamples [windowEnd].time - spectralFluxSamples [windowStart].time,
			windowEnd - windowStart
		);
	}
}