package at.a5monitor;

import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.util.concurrent.LinkedBlockingQueue;
import java.util.concurrent.TimeUnit;

/** Hält die Verbindung zum PC-Programm. Zeilen vom PC: "D json", "I bild", "P programm symbol", andere Buchstaben mit einem JSON-Wert. Zeilen zum PC: "A5 schlüssel", "C befehl". */
class Link extends Thread {
    interface Listener {
        void onState(Link from, boolean online);
        void onLine(Link from, char kind, String body);
    }

    private static final int SILENCE_MS = 6000;
    private final String host, token;
    private final int port;
    private final Listener listener;
    private volatile boolean closed;
    private volatile Socket socket;
    private final LinkedBlockingQueue<String> out = new LinkedBlockingQueue<String>(50);

    Link(String host, int port, String token, Listener listener) {
        super("pc-link");
        this.host = host; this.port = port; this.token = token; this.listener = listener;
    }

    void send(String cmd) { out.offer(cmd); }

    void close() { closed = true; interrupt(); shut(socket); }

    private static void shut(Socket s) { if (s != null) try { s.close(); } catch (IOException ignored) { } }

    @Override public void run() {
        // Beim ersten Fehlschlag einmal melden, damit der Bildschirm auch ohne PC wieder ausgehen darf.
        boolean reported = false;
        long started = System.nanoTime();
        while (!closed) {
            boolean online = false;
            final Socket s = new Socket();
            socket = s;
            Thread writer = null;
            try {
                s.connect(new InetSocketAddress(host, port), 3000);
                s.setSoTimeout(SILENCE_MS);
                s.setTcpNoDelay(true);
                out.clear();
                final OutputStream o = s.getOutputStream();
                o.write(("A5 " + token + "\n").getBytes("UTF-8"));
                writer = new Thread("pc-link-out") { @Override public void run() {
                    try { while (true) { o.write(("C " + out.take() + "\n").getBytes("UTF-8")); o.flush(); } }
                    catch (InterruptedException ignored) { } catch (IOException ignored) { }
                }};
                writer.start();
                BufferedReader r = new BufferedReader(new InputStreamReader(s.getInputStream(), "UTF-8"));
                String line;
                while (!closed && (line = r.readLine()) != null) {
                    if (line.length() < 1) continue;
                    if (!online) { online = true; reported = false; listener.onState(this, true); }
                    listener.onLine(this, line.charAt(0), line.length() > 2 ? line.substring(2) : "");
                }
            } catch (IOException ignored) {
            } finally {
                if (writer != null) writer.interrupt();
                shut(s);
            }
            if (closed) return;
            if (online || (!reported && TimeUnit.NANOSECONDS.toMillis(System.nanoTime() - started) > SILENCE_MS)) {
                reported = true;
                listener.onState(this, false);
            }
            try { Thread.sleep(1000); } catch (InterruptedException e) { if (closed) return; }
        }
    }
}
