package com.offlineludo;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.net.Uri;
import android.webkit.WebChromeClient;
import android.graphics.Color;
import android.os.Bundle;
import android.os.Vibrator;
import android.view.View;
import android.view.Window;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.ValueCallback;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;

import java.io.IOException;
import java.io.InputStream;

/**
 * Hosts the game in a WebView. Everything is served from the APK's own assets through shouldInterceptRequest on a fake
 * https origin (so localStorage works and nothing can leave the device: the app has no INTERNET permission, and any
 * request that is not an app asset is answered with 404 here as well).
 */
public class MainActivity extends Activity {
    private static final String HOST = "appassets.ludo.local";
    private WebView web;
    private static final int PICK_IMAGE = 4711;
    private Vibrator vibrator;
    private ValueCallback<Uri[]> filePicker;

    public class Bridge {
        @JavascriptInterface
        public void vibrate(int ms) {
            if (vibrator != null && ms > 0 && ms <= 1000) vibrator.vibrate((long) ms);
        }

        /** The dice: java.security.SecureRandom.nextInt(bound). */
        @JavascriptInterface
        public int secureInt(int bound) {
            return DiceRng.nextInt(bound);
        }

        /** Colours the status bar to match the theme (the bottom navigation bar stays hidden). */
        @JavascriptInterface
        public void setSystemBars(final int color, final boolean lightIcons) {
            runOnUiThread(new Runnable() {
                @Override
                public void run() {
                    getWindow().setStatusBarColor(color);
                    View decor = getWindow().getDecorView();
                    int flags = decor.getSystemUiVisibility();
                    decor.setSystemUiVisibility(lightIcons ? (flags | View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR) : (flags & ~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR));
                }
            });
        }
    }

    /** Full screen: both the navigation bar and the status bar are hidden (swipe from an edge to peek). */
    private void hideNavigationBar() {
        getWindow().getDecorView().setSystemUiVisibility(
                (getWindow().getDecorView().getSystemUiVisibility() & View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR)
                        | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                        | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                        | View.SYSTEM_UI_FLAG_FULLSCREEN
                        | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION
                        | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                        | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
    }

    @Override
    public void onWindowFocusChanged(boolean hasFocus) {
        super.onWindowFocusChanged(hasFocus);
        if (hasFocus) hideNavigationBar();
    }

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        Window w = getWindow();
        w.addFlags(WindowManager.LayoutParams.FLAG_FULLSCREEN);
        w.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        w.setStatusBarColor(Color.parseColor("#06194A"));
        w.setNavigationBarColor(Color.parseColor("#06194A"));
        vibrator = (Vibrator) getSystemService(Context.VIBRATOR_SERVICE);

        web = new WebView(this);
        web.setBackgroundColor(Color.parseColor("#06194A"));
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setAllowFileAccess(false);
        s.setAllowContentAccess(false);
        s.setAllowFileAccessFromFileURLs(false);
        s.setAllowUniversalAccessFromFileURLs(false);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setSupportZoom(false);
        s.setBuiltInZoomControls(false);
        s.setCacheMode(WebSettings.LOAD_NO_CACHE);
        web.setOverScrollMode(View.OVER_SCROLL_NEVER);
        web.setLongClickable(false);
        web.setHapticFeedbackEnabled(false);
        web.addJavascriptInterface(new Bridge(), "AndroidBridge");
        web.setWebViewClient(new WebViewClient() {
            @Override
            public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
                return serve(r.getUrl().getHost(), r.getUrl().getPath());
            }

            @Override
            public boolean shouldOverrideUrlLoading(WebView v, String url) {
                return true;   // never navigate anywhere else
            }
        });
        // <input type=file> (profile photo from the gallery) -> the system picker; no storage permission needed.
        web.setWebChromeClient(new WebChromeClient() {
            @Override
            public boolean onShowFileChooser(WebView v, ValueCallback<Uri[]> callback, FileChooserParams params) {
                if (filePicker != null) filePicker.onReceiveValue(null);
                filePicker = callback;
                Intent i = new Intent(Intent.ACTION_GET_CONTENT);
                i.addCategory(Intent.CATEGORY_OPENABLE);
                i.setType("image/*");
                try {
                    startActivityForResult(Intent.createChooser(i, "Choose a profile picture"), PICK_IMAGE);
                } catch (Exception e) {
                    filePicker = null;
                    callback.onReceiveValue(null);
                    return false;
                }
                return true;
            }
        });
        setContentView(web);
        hideNavigationBar();
        if (state == null) web.loadUrl("https://" + HOST + "/index.html");
        else web.restoreState(state);
    }

    private WebResourceResponse serve(String host, String path) {
        if (!HOST.equals(host) || path == null) return notFound();
        if (path.equals("/")) path = "/index.html";
        if (path.contains("..")) return notFound();
        String mime = path.endsWith(".html") ? "text/html" : path.endsWith(".js") ? "text/javascript"
                : path.endsWith(".css") ? "text/css" : path.endsWith(".png") ? "image/png"
                : path.endsWith(".mp3") ? "audio/mpeg" : path.endsWith(".ogg") ? "audio/ogg" : path.endsWith(".wav") ? "audio/wav" : path.endsWith(".m4a") ? "audio/mp4" : "application/octet-stream";
        try {
            InputStream in = getAssets().open("www" + path);
            return new WebResourceResponse(mime, "UTF-8", in);
        } catch (IOException e) {
            return notFound();
        }
    }

    private WebResourceResponse notFound() {
        return new WebResourceResponse("text/plain", "UTF-8", 404, "Not Found", new java.util.HashMap<String, String>(),
                new java.io.ByteArrayInputStream(new byte[0]));
    }

    @Override
    protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request != PICK_IMAGE || filePicker == null) return;
        filePicker.onReceiveValue(WebChromeClient.FileChooserParams.parseResult(result, data));
        filePicker = null;
    }

    @Override
    public void onBackPressed() {
        web.evaluateJavascript("(function(){try{return !!globalThis.__ludoBack()}catch(e){return false}})()", new ValueCallback<String>() {
            @Override
            public void onReceiveValue(String handled) {
                if (!"true".equals(handled)) finish();
            }
        });
    }

    @Override
    protected void onPause() {
        super.onPause();
        web.onPause();
    }

    @Override
    protected void onResume() {
        super.onResume();
        web.onResume();
    }

    @Override
    protected void onSaveInstanceState(Bundle out) {
        super.onSaveInstanceState(out);
        web.saveState(out);
    }

    @Override
    protected void onDestroy() {
        web.destroy();
        super.onDestroy();
    }
}
