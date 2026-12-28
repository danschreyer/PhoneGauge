package at.a5monitor;

import android.media.AudioFormat;
import android.media.AudioManager;
import android.media.AudioRecord;
import android.media.MediaRecorder;

import java.io.IOException;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.util.Arrays;

/** Schickt den Ton vom Mikrofon über eine eigene Verbindung zum PC: 16 Bit, ein Kanal, 48 kHz. Gespeichert wird nichts. */
class Mic extends Thread {
    private static final int RATE = 48000, CHUNK = RATE / 100 * 2; // 10 ms
    private final String host, token;
    private final int port;
    private final Runnable forbidden;
    private final AudioManager audio;
    private volatile boolean closed;
    private volatile Socket socket;

    Mic(String host, int port, String token, Runnable forbidden, AudioManager audio) {
        super("mikrofon");
        this.host = host; this.port = port; this.token = token; this.forbidden = forbidden; this.audio = audio;
    }

    void close() { closed = true; Socket s = socket; if (s != null) try { s.close(); } catch (IOException ignored) { } }

    @Override public void run() {
        android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_URGENT_AUDIO);
        AudioRecord r = null;
        final Socket s = new Socket();
        socket = s;
        try {
            int least = AudioRecord.getMinBufferSize(RATE, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT);
            r = new AudioRecord(MediaRecorder.AudioSource.MIC, RATE, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, Math.max(least, CHUNK * 4));
            if (r.getState() != AudioRecord.STATE_INITIALIZED) { forbidden.run(); return; }
            if (closed) return;
            s.connect(new InetSocketAddress(host, port), 3000);
            s.setTcpNoDelay(true);
            // Stockt das Kabel, soll sich nur wenig Ton anstauen.
            s.setSendBufferSize(CHUNK * 8);
            OutputStream o = s.getOutputStream();
            o.write(("A5M " + token + "\n").getBytes("UTF-8"));
            r.startRecording();
            if (r.getRecordingState() != AudioRecord.RECORDSTATE_RECORDING) { forbidden.run(); return; }
            byte[] b = new byte[CHUNK];
            boolean call = false;
            for (int i = 0; !closed; i++) {
                int n = r.read(b, 0, b.length);
                if (n < 0) return;
                // Ein Telefonat am Handy geht den PC nichts an: Solange es läuft, kommt dort nur Stille an.
                if (i % 20 == 0) call = audio.getMode() == AudioManager.MODE_IN_CALL || audio.getMode() == AudioManager.MODE_IN_COMMUNICATION;
                if (call) Arrays.fill(b, (byte) 0);
                o.write(b, 0, n);
            }
        } catch (IOException ignored) {
            // Der PC bittet von selbst noch einmal, wenn kein Ton ankommt.
        } catch (SecurityException e) {
            forbidden.run();
        } finally {
            if (r != null) r.release();
            try { s.close(); } catch (IOException ignored) { }
        }
    }
}
