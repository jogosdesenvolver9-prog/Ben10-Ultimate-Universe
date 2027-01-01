package com.kaikodev.omnitrixvision;

import android.app.Activity;
import android.graphics.Bitmap;
import android.os.SystemClock;
import android.util.Log;

import com.google.mediapipe.framework.image.BitmapImageBuilder;
import com.google.mediapipe.framework.image.MPImage;
import com.google.mediapipe.tasks.core.BaseOptions;
import com.google.mediapipe.tasks.vision.core.ImageProcessingOptions;
import com.google.mediapipe.tasks.vision.core.RunningMode;
import com.google.mediapipe.tasks.vision.handlandmarker.HandLandmarker;
import com.google.mediapipe.tasks.vision.handlandmarker.HandLandmarkerResult;

import java.nio.ByteBuffer;
import java.util.List;
import java.util.concurrent.atomic.AtomicReference;

public final class OmnitrixHandTracker {
    private static final String TAG = "OmnitrixHandTracker";
    private final Activity activity;
    private final AtomicReference<float[]> latest = new AtomicReference<>(new float[0]);
    private HandLandmarker landmarker;
    private long lastTimestampMs = 0L;
    private volatile boolean initialized = false;

    public OmnitrixHandTracker(Activity activity) {
        this.activity = activity;
    }

    public synchronized boolean initialize() {
        if (initialized) return true;
        try {
            BaseOptions baseOptions = BaseOptions.builder()
                .setModelAssetPath("hand_landmarker.task")
                .build();

            HandLandmarker.HandLandmarkerOptions options =
                HandLandmarker.HandLandmarkerOptions.builder()
                    .setBaseOptions(baseOptions)
                    .setRunningMode(RunningMode.LIVE_STREAM)
                    .setNumHands(1)
                    .setMinHandDetectionConfidence(0.55f)
                    .setMinHandPresenceConfidence(0.50f)
                    .setMinTrackingConfidence(0.50f)
                    .setResultListener(this::onResult)
                    .setErrorListener(error -> {
                        latest.set(new float[0]);
                        Log.e(TAG, "MediaPipe inference error", error);
                    })
                    .build();

            landmarker = HandLandmarker.createFromOptions(activity, options);
            initialized = landmarker != null;
            return initialized;
        } catch (Exception exception) {
            Log.e(TAG, "Could not initialize MediaPipe Tasks Vision.", exception);
            initialized = false;
            return false;
        }
    }

    public void detect(byte[] rgba, int width, int height, int rotationDegrees) {
        if (!initialized || landmarker == null || rgba == null || width <= 0 || height <= 0) return;
        Bitmap bitmap = null;
        MPImage image = null;
        try {
            bitmap = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
            bitmap.copyPixelsFromBuffer(ByteBuffer.wrap(rgba));
            image = new BitmapImageBuilder(bitmap).build();

            ImageProcessingOptions processing = ImageProcessingOptions.builder()
                .setRotationDegrees(rotationDegrees)
                .build();

            long timestamp = Math.max(SystemClock.uptimeMillis(), lastTimestampMs + 1L);
            lastTimestampMs = timestamp;
            landmarker.detectAsync(image, processing, timestamp);
        } catch (Exception exception) {
            if (image != null) image.close();
            if (bitmap != null && !bitmap.isRecycled()) bitmap.recycle();
            Log.w(TAG, "Could not submit camera frame.", exception);
        }
    }

    private void onResult(HandLandmarkerResult result, MPImage inputImage) {
        try {
            List<List<com.google.mediapipe.tasks.components.containers.NormalizedLandmark>> hands = result.landmarks();
            if (hands == null || hands.isEmpty() || hands.get(0).size() < 21) {
                latest.set(new float[0]);
                return;
            }

            List<com.google.mediapipe.tasks.components.containers.NormalizedLandmark> points = hands.get(0);
            float[] output = new float[63];
            for (int i = 0; i < 21; i++) {
                output[i * 3] = points.get(i).x();
                output[i * 3 + 1] = points.get(i).y();
                output[i * 3 + 2] = points.get(i).z();
            }
            latest.set(output);
        } catch (Exception exception) {
            Log.e(TAG, "Failed to read hand landmarks.", exception);
            latest.set(new float[0]);
        } finally {
            if (inputImage != null) inputImage.close();
        }
    }

    public float[] getLatestLandmarks() {
        return latest.get();
    }

    public synchronized void close() {
        initialized = false;
        latest.set(new float[0]);
        if (landmarker != null) {
            landmarker.close();
            landmarker = null;
        }
    }
}
