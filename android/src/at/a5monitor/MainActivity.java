package at.a5monitor;

import android.app.Activity;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.graphics.Color;
import android.os.BatteryManager;
import android.os.Bundle;
import android.os.Vibrator;
import android.view.View;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.WebView;
import android.webkit.WebViewClient;

/** Zeigt die PC-Werte. Verbunden wird nur, solange die App sichtbar ist; danach ruht alles und braucht keinen Akku. */
public class MainActivity extends Activity implements Link.Listener {
    private static final int ALWAYS = WindowManager.LayoutParams.FLAG_SHOW_WHEN_LOCKED
            | WindowManager.LayoutParams.FLAG_DISMISS_KEYGUARD
            | WindowManager.LayoutParams.FLAG_FULLSCREEN;
    private static final int ONLINE = WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON
            | WindowManager.LayoutParams.FLAG_TURN_SCREEN_ON;

    private WebView web;
    private boolean pageReady, isOnline;
    private volatile Link link;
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
        saveToken(getIntent());
        web = new WebView(this);
        web.setBackgroundColor(Color.BLACK);
        web.setOverScrollMode(View.OVER_SCROLL_NEVER);
        web.setHapticFeedbackEnabled(false);
        web.getSettings().setJavaScriptEnabled(true);
        // Die Schriftgröße der Handy-Einstellungen soll das Layout nicht sprengen.
        web.getSettings().setTextZoom(100);
        web.addJavascriptInterface(new Bridge(), "A5");
        web.setWebViewClient(new WebViewClient() {
            @Override public void onPageFinished(WebView v, String url) {
                pageReady = true;
                if (phone != null) js(phone);
            }
        });
        setContentView(web);
        web.loadUrl("file:///android_asset/index.html");
    }

    @Override protected void onNewIntent(Intent i) {
        super.onNewIntent(i);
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
        startLink();
    }

    @Override protected void onStop() {
        stopLink();
        unregisterReceiver(battery);
        super.onStop();
    }

    private void startLink() { link = new Link("127.0.0.1", 47800, token(), this); link.start(); }

    private void stopLink() { Link l = link; link = null; if (l != null) l.close(); }

    @Override public void onWindowFocusChanged(boolean focus) {
        super.onWindowFocusChanged(focus);
        if (focus) getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
                | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
    }

    @Override public void onBackPressed() { }

    @Override protected void onDestroy() { web.destroy(); super.onDestroy(); }

    private float brightness() {
        int b = getPreferences(MODE_PRIVATE).getInt("bright", -1);
        return b < 1 || b > 100 ? WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE : b / 100f;
    }

    private void js(String s) { if (pageReady) web.evaluateJavascript(s, null); }

    @Override public void onState(final Link from, final boolean online) {
        runOnUiThread(new Runnable() { @Override public void run() {
            if (from != link) return;
            WindowManager.LayoutParams p = getWindow().getAttributes();
            p.screenBrightness = online ? brightness() : 0f;
            isOnline = online;
            getWindow().setAttributes(p);
            // Ohne PC darf der Bildschirm nach der eingestellten Zeit von selbst ausgehen.
            if (online) getWindow().addFlags(ONLINE); else { getWindow().clearFlags(ONLINE); js("onOffline()"); }
        }});
    }

    @Override public void onLine(final Link from, final char kind, final String body) {
        runOnUiThread(new Runnable() { @Override public void run() {
            if (from != link) return;
            if (kind == 'D') js("onData(" + body + ")");
            else if (kind == 'I') js("onArt('" + body + "')");
            else if (kind == 'P') js("onIcon('" + body + "')");
        }});
    }

    private class Bridge {
        @JavascriptInterface public void send(String cmd) { Link l = link; if (l != null) l.send(cmd); }
        @JavascriptInterface public String load() { return getPreferences(MODE_PRIVATE).getString("config", ""); }
        @JavascriptInterface public void save(String json) { getPreferences(MODE_PRIVATE).edit().putString("config", json).apply(); }
        /** 1 bis 100 Prozent, alles andere: so hell, wie es am Handy eingestellt ist. */
        @JavascriptInterface public void bright(int percent) {
            getPreferences(MODE_PRIVATE).edit().putInt("bright", percent).apply();
            runOnUiThread(new Runnable() { @Override public void run() {
                if (!isOnline) return;
                WindowManager.LayoutParams p = getWindow().getAttributes();
                p.screenBrightness = brightness();
                getWindow().setAttributes(p);
            }});
        }
        @JavascriptInterface public void buzz() {
            Vibrator v = (Vibrator) getSystemService(VIBRATOR_SERVICE);
            if (v != null) v.vibrate(18);
        }
    }
}
