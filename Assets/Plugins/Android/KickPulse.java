package kr.mintpark.kickandball;

import android.app.Activity;
import android.content.Context;
import android.os.Build;
import android.os.VibrationAttributes;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.os.VibratorManager;

/** Android 8+. One native call schedules the two pulses, independent of FPS. */
public final class KickPulse {
    private static Vibrator motor;
    private static VibrationEffect single, pair;
    private KickPulse() {}

    private static final class Android12 {
        static Vibrator find(Context app) {
            VibratorManager manager = app.getSystemService(VibratorManager.class);
            return manager == null ? null : manager.getDefaultVibrator();
        }
    }
    private static final class Android13 {
        // A synchronised on-screen impact. Let the device apply its own media policy.
        static final VibrationAttributes hit =
            VibrationAttributes.createForUsage(VibrationAttributes.USAGE_MEDIA);
        static void trigger(Vibrator v, VibrationEffect cue) {
            v.vibrate(cue, hit);
        }
    }

    public static boolean prepare(Activity activity, int firstMs, int gapMs, int secondMs) {
        Context app = activity.getApplicationContext();
        motor = Build.VERSION.SDK_INT >= 31 ? Android12.find(app) : app.getSystemService(Vibrator.class);
        if (motor == null || !motor.hasVibrator()) {
            motor = null;
            return false;
        }
        single = VibrationEffect.createOneShot(18, VibrationEffect.DEFAULT_AMPLITUDE);
        // The 2-argument overload alternates OFF, ON, OFF, ON. -1 = no repeat.
        pair = VibrationEffect.createWaveform(new long[]{0, firstMs, gapMs, secondMs}, -1);
        return true;
    }

    public static void play(boolean homeRun) {
        if (motor == null) return;
        VibrationEffect cue = homeRun ? pair : single;
        if (Build.VERSION.SDK_INT >= 33) Android13.trigger(motor, cue);
        else motor.vibrate(cue);
    }

    public static void cancel() {
        if (motor != null) motor.cancel();
    }
}
