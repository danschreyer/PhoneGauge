package at.a5monitor;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.graphics.Color;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.media.AudioManager;
import android.os.BatteryManager;
import android.os.Bundle;
import android.os.SystemClock;
import android.os.Handler;
import android.os.Vibrator;
import android.speech.tts.TextToSpeech;
import android.speech.tts.UtteranceProgressListener;
import android.view.View;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import org.json.JSONException;
import org.json.JSONObject;

import java.util.HashMap;
import java.util.Locale;

/** Zeigt die PC-Werte. Verbunden wird nur, solange die App sichtbar ist; danach ruht alles und braucht keinen Akku. */
public class MainActivity extends Activity implements Link.Listener {
    private static final int ALWAYS = WindowManager.LayoutParams.FLAG_SHOW_WHEN_LOCKED
            | WindowManager.LayoutParams.FLAG_FULLSCREEN;
    private static final int ONLINE = WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON
            | WindowManager.LayoutParams.FLAG_TURN_SCREEN_ON;

    private WebView web;
    private boolean pageReady, isOnline, awake, ringing, relink;
    /** Das Handy wird auch sonst benutzt. Dann bleibt die Sperre in Ruhe, und ohne PC macht die App Platz, statt schwarz zu werden. */
    private boolean daily;
    /** So lange bleibt der Bildschirm auch ohne PC an, weil der gerade eine neue Version einrichtet. */
    private volatile long holdUntil;
    private String lang = "de", hello;
    private final Handler later = new Handler();
    /** Spätestens dann darf der Bildschirm ohne PC ausgehen, auch wenn die Seite sich nicht meldet. */
    private final Runnable dim = new Runnable() { @Override public void run() { dim(); } };
    private final Runnable noPc = new Runnable() { @Override public void run() {
        if (isOnline || !daily || ringing) return;
        Toast.makeText(MainActivity.this, lang.equals("de") ? "Kein PC verbunden. Steck das Kabel an und schalte den PC ein." : "No PC connected. Plug in the cable and turn on the PC.", Toast.LENGTH_LONG).show();
        moveTaskToBack(true);
    } };
    private TextToSpeech voice;
    private float room = -1, shownLight = -1;
    private volatile Link link;
    private Mic mic;
    private String phone;

    private final BroadcastReceiver battery = new BroadcastReceiver() {
        @Override public void onReceive(Context c, Intent i) {
            int level = i.getIntExtra(BatteryManager.EXTRA_LEVEL, 0) * 100 / Math.max(1, i.getIntExtra(BatteryManager.EXTRA_SCALE, 100));
            float temp = i.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, 0) / 10f;
            phone = "onPhone(" + level + "," + temp + "," + (i.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0) + ")";
            js(phone);
        }
    };

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        getWindow().addFlags(ALWAYS | ONLINE);
        setDaily(getPreferences(MODE_PRIVATE).getBoolean("daily", false));
        saveToken(getIntent());
        web = new WebView(this);
        web.setBackgroundColor(Color.BLACK);
        web.setOverScrollMode(View.OVER_SCROLL_NEVER);
        web.setHapticFeedbackEnabled(false);
        web.getSettings().setJavaScriptEnabled(true);
        // Die Schriftgröße der Handy-Einstellungen soll das Layout nicht sprengen.
        web.getSettings().setTextZoom(100);
        // Wecker und Klickgeräusche sollen ohne vorheriges Antippen gehen.
        web.getSettings().setMediaPlaybackRequiresUserGesture(false);
        web.addJavascriptInterface(new Bridge(), "A5");
        web.setWebViewClient(new WebViewClient() {
            @Override public void onPageFinished(WebView v, String url) {
                pageReady = true;
                if (phone != null) js(phone);
                if (hello != null) js(hello);
                if (relink) { relink = false; if (link != null) { stopLink(); startLink(); } }
                if (ringing) js("onAlarm()");
            }
        });
        setContentView(web);
        lang = getPreferences(MODE_PRIVATE).getString("lang", Locale.getDefault().getLanguage().equals("de") ? "de" : "en");
        open();
        ring(getIntent());
    }

    private void open() { pageReady = false; web.loadUrl("file:///android_asset/" + (lang.equals("de") ? "index.html" : "index." + lang + ".html")); }

    /** Der PC schickt beim Verbinden Sprache und Namen aus der Einrichtung. */
    private void welcome(String json) {
        try {
            JSONObject o = new JSONObject(json);
            String l = o.optString("lang", lang);
            if (o.optBoolean("daily", false) != daily) { setDaily(!daily); getPreferences(MODE_PRIVATE).edit().putBoolean("daily", daily).apply(); }
            hello = "onLine('Z'," + json + ")";
            if (!l.equals(lang) && (l.equals("de") || l.equals("en"))) {
                lang = l;
                getPreferences(MODE_PRIVATE).edit().putString("lang", l).apply();
                // Bilder und Symbole schickt der PC nur einmal je Verbindung, die neue Seite braucht sie noch einmal.
                relink = true;
                open();
            } else js(hello);
        } catch (JSONException ignored) { }
    }

    private void setDaily(boolean on) {
        daily = on;
        int f = WindowManager.LayoutParams.FLAG_DISMISS_KEYGUARD;
        if (on) getWindow().clearFlags(f); else getWindow().addFlags(f);
    }

    private void dim() {
        later.removeCallbacks(dim);
        if (isOnline) return;
        long rest = holdUntil - SystemClock.elapsedRealtime();
        if (rest > 0) { later.postDelayed(dim, rest); return; }
        awake = false;
        applyLight();
        if (!ringing) getWindow().clearFlags(ONLINE);
        if (daily && !ringing) moveTaskToBack(true);
    }

    /** Der Wecker hat die App geöffnet: Bildschirm an, auch wenn der PC aus ist. */
    private void ring(Intent i) {
        if (i == null || !i.getBooleanExtra("alarm", false)) return;
        i.removeExtra("alarm");
        ringing = true;
        getWindow().addFlags(ONLINE);
        applyLight();
        js("onAlarm()");
    }

    @Override protected void onNewIntent(Intent i) {
        super.onNewIntent(i);
        ring(i);
        if (saveToken(i) && link != null) { stopLink(); startLink(); }
    }

    /** Liefert true, wenn sich der Schlüssel geändert hat. */
    private boolean saveToken(Intent i) {
        String t = i == null ? null : i.getStringExtra("token");
        if (t == null || t.equals(token())) return false;
        getPreferences(MODE_PRIVATE).edit().putString("token", t).apply();
        return true;
    }

    private String token() { return getPreferences(MODE_PRIVATE).getString("token", ""); }

    @Override protected void onStart() {
        super.onStart();
        registerReceiver(battery, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        web.resumeTimers();
        web.onResume();
        startLink();
        watchLight();
        if (daily) { isOnline = false; later.postDelayed(noPc, 4000); }
    }

    @Override protected void onStop() {
        later.removeCallbacks(noPc);
        stopLink();
        // Unsichtbar rechnet die Seite nichts, das spart Akku. Der Wecker kommt von Android und öffnet die App selbst.
        web.onPause();
        web.pauseTimers();
        sensors().unregisterListener(light);
        unregisterReceiver(battery);
        super.onStop();
    }

    private void startLink() { link = new Link("127.0.0.1", 47800, token(), this); link.start(); }

    /** Das Handy als Mikrofon vom PC. Der PC schaltet es nur ein, solange dort ein Programm zuhört. */
    private void mic(boolean on) {
        if (mic != null) { mic.close(); mic = null; }
        if (!on) return;
        mic = new Mic("127.0.0.1", 47800, token(), new Runnable() { @Override public void run() { Link l = link; if (l != null) l.send("micfail"); } }, (AudioManager) getSystemService(AUDIO_SERVICE));
        mic.start();
    }

    private void stopLink() { mic(false); Link l = link; link = null; if (l != null) l.close(); }

    @Override public void onWindowFocusChanged(boolean focus) {
        super.onWindowFocusChanged(focus);
        if (focus) getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
                | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
    }

    @Override public void onBackPressed() { if (daily) moveTaskToBack(true); }

    @Override protected void onDestroy() { later.removeCallbacksAndMessages(null); endVoice(); web.destroy(); super.onDestroy(); }

    private static final int BY_ROOM = -2;
    private int wish() { return getPreferences(MODE_PRIVATE).getInt("bright", -1); }

    private float brightness() {
        int b = wish();
        if (b == BY_ROOM && room >= 0) return roomLight();
        return b < 1 || b > 100 ? WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE : b / 100f;
    }

    /** Das Auge empfindet Licht logarithmisch: dunkles Zimmer 4 %, Schreibtischlampe um 45 %, Tageslicht 100 %. */
    private float roomLight() { return Math.max(.04f, Math.min(1f, (float) (.04 + .3 * Math.log10(1 + room / 4)))); }

    private SensorManager sensors() { return (SensorManager) getSystemService(SENSOR_SERVICE); }

    private final SensorEventListener light = new SensorEventListener() {
        @Override public void onSensorChanged(SensorEvent e) {
            room = room < 0 ? e.values[0] : room + (e.values[0] - room) * .25f;
            // Kleine Schwankungen auslassen, sonst flackert die Anzeige.
            if (isOnline && Math.abs(roomLight() - shownLight) > .03f) applyLight();
        }
        @Override public void onAccuracyChanged(Sensor s, int accuracy) { }
    };

    private void watchLight() {
        sensors().unregisterListener(light);
        room = -1;
        Sensor s = sensors().getDefaultSensor(Sensor.TYPE_LIGHT);
        if (wish() == BY_ROOM && s != null) sensors().registerListener(light, s, SensorManager.SENSOR_DELAY_NORMAL);
    }

    private void applyLight() {
        WindowManager.LayoutParams p = getWindow().getAttributes();
        p.screenBrightness = ringing ? 1f : awake || daily ? brightness() : 0f;
        shownLight = roomLight();
        getWindow().setAttributes(p);
    }

    private void endRing() {
        ringing = false;
        applyLight();
        if (isOnline) return;
        getWindow().clearFlags(ONLINE);
        if (daily) moveTaskToBack(true);
    }

    private void speak(final String text) {
        if (voice != null) voice.shutdown();
        voice = new TextToSpeech(this, new TextToSpeech.OnInitListener() { @Override public void onInit(int state) {
            if (voice == null) return;
            if (state != TextToSpeech.SUCCESS || voice.setLanguage(lang.equals("de") ? Locale.GERMAN : Locale.ENGLISH) < TextToSpeech.LANG_AVAILABLE) { js("onNoVoice()"); endVoice(); return; }
            voice.setOnUtteranceProgressListener(new UtteranceProgressListener() {
                @Override public void onStart(String id) { }
                @Override public void onDone(String id) { runOnUiThread(new Runnable() { @Override public void run() { endVoice(); } }); }
                @Override public void onError(String id) { onDone(id); }
            });
            HashMap<String, String> p = new HashMap<String, String>();
            p.put(TextToSpeech.Engine.KEY_PARAM_UTTERANCE_ID, "a5");
            voice.speak(text, TextToSpeech.QUEUE_FLUSH, p);
        }});
    }

    /** Die Stimme belegt viel Speicher, deshalb bleibt sie nicht geladen. */
    private void endVoice() { if (voice != null) { voice.shutdown(); voice = null; } }

    private void js(String s) { if (pageReady) web.evaluateJavascript(s, null); }

    @Override public void onState(final Link from, final boolean online) {
        runOnUiThread(new Runnable() { @Override public void run() {
            if (from != link) return;
            isOnline = online;
            later.removeCallbacks(dim);
            later.removeCallbacks(noPc);
            if (online) { holdUntil = 0; awake = true; applyLight(); getWindow().addFlags(ONLINE); return; }
            mic(false);
            // Die Seite spielt noch den Abschied und meldet sich danach mit gone(). Erst dann geht der Bildschirm aus.
            js("onOffline()");
            later.postDelayed(dim, awake ? 9000 : 0);
        }});
    }

    @Override public void onLine(final Link from, final char kind, final String body) {
        runOnUiThread(new Runnable() { @Override public void run() {
            if (from != link) return;
            if (kind == 'U') mic(body.trim().equals("1"));
            if (kind == 'Z') welcome(body);
            else if (kind == 'D') js("onData(" + body + ")");
            else if (kind == 'I') js("onArt('" + body + "')");
            else if (kind == 'P') js("onIcon('" + body + "')");
            else if (kind >= 'A' && kind <= 'Z') js("onLine('" + kind + "'," + body + ")");
        }});
    }

    private class Bridge {
        @JavascriptInterface public void send(String cmd) { Link l = link; if (l != null) l.send(cmd); }
        @JavascriptInterface public void gone() { runOnUiThread(new Runnable() { @Override public void run() { dim(); } }); }
        @JavascriptInterface public void hold(int ms) { holdUntil = SystemClock.elapsedRealtime() + Math.min(ms, 300000); }
        @JavascriptInterface public String load() { return getPreferences(MODE_PRIVATE).getString("config", ""); }
        @JavascriptInterface public void save(String json) { getPreferences(MODE_PRIVATE).edit().putString("config", json).apply(); }
        /** Zeitpunkt in Millisekunden, 0 löscht den Wecker. Er klingelt auch, wenn der PC aus ist. */
        @JavascriptInterface public void alarm(String at) {
            long t = Long.parseLong(at);
            AlarmManager m = (AlarmManager) getSystemService(ALARM_SERVICE);
            Intent i = new Intent(MainActivity.this, MainActivity.class).putExtra("alarm", true).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            PendingIntent p = PendingIntent.getActivity(MainActivity.this, 1, i, PendingIntent.FLAG_UPDATE_CURRENT);
            if (t > 0) m.setAlarmClock(new AlarmManager.AlarmClockInfo(t, p), p); else m.cancel(p);
        }
        @JavascriptInterface public void alarmOff() { runOnUiThread(new Runnable() { @Override public void run() { endRing(); } }); }
        @JavascriptInterface public void speak(final String text) { runOnUiThread(new Runnable() { @Override public void run() { MainActivity.this.speak(text); } }); }
        /** Hebt die Lautstärke vom Handy auf mindestens so viele Prozent. */
        @JavascriptInterface public void loud(int percent) {
            AudioManager a = (AudioManager) getSystemService(AUDIO_SERVICE);
            int want = a.getStreamMaxVolume(AudioManager.STREAM_MUSIC) * percent / 100;
            if (a.getStreamVolume(AudioManager.STREAM_MUSIC) < want) a.setStreamVolume(AudioManager.STREAM_MUSIC, want, 0);
        }
        @JavascriptInterface public void warn() {
            Vibrator v = (Vibrator) getSystemService(VIBRATOR_SERVICE);
            if (v != null) v.vibrate(new long[] { 0, 350, 180, 350, 180, 350 }, -1);
        }
        /** 1 bis 100 Prozent, -2: nach dem Licht im Zimmer, alles andere: so hell, wie es am Handy eingestellt ist. */
        @JavascriptInterface public void bright(int percent) {
            getPreferences(MODE_PRIVATE).edit().putInt("bright", percent).apply();
            runOnUiThread(new Runnable() { @Override public void run() {
                watchLight();
                applyLight();
            }});
        }
        @JavascriptInterface public void buzz() {
            Vibrator v = (Vibrator) getSystemService(VIBRATOR_SERVICE);
            if (v != null) v.vibrate(18);
        }
    }
}
