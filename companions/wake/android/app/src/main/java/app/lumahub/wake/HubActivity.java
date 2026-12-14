package app.lumahub.wake;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.net.http.SslError;
import android.os.Bundle;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.webkit.*;
import android.widget.*;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.util.Collections;
import org.json.JSONException;
import org.json.JSONTokener;

/** Luma LAN panel and Wake in one app. External intents never select the WebView origin. */
public final class HubActivity extends Activity {
    private static final int INK = 0xfff2f3ff, MINT = 0xff68edca, MUTED = 0xffc2c6df, DARK = 0xff101424;
    private static final int CAMERA = 12;
    private static final String SCAN = "https://scan.luma.invalid";
    private SharedPreferences local;
    private LinearLayout stack;
    private WebView panel;
    private String origin;
    private PermissionRequest pending;
    private AlertDialog prompt;
    private boolean active, waiting, polling;

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        local = getSharedPreferences("wake", MODE_PRIVATE);
        String host = Target.hubOrigin(local.getString("origin", null));
        if (host == null) home("");
        else open(host, null);
    }

    private int dp(int n) { return Math.round(n * getResources().getDisplayMetrics().density); }

    @SuppressWarnings("deprecation")
    private void present(View view) {
        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(DARK);
        root.setOnApplyWindowInsetsListener((v, s) -> {
            v.setPadding(s.getSystemWindowInsetLeft(), s.getSystemWindowInsetTop(),
                s.getSystemWindowInsetRight(), s.getSystemWindowInsetBottom());
            return s;
        });
        root.addView(view, new FrameLayout.LayoutParams(-1, -1));
        setContentView(root);
    }

    private void text(String value, int size, int color) {
        TextView t = new TextView(this);
        t.setText(value);
        t.setTextSize(size);
        t.setTextColor(color);
        if (size >= 23) t.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        t.setPadding(0, dp(6), 0, dp(6));
        stack.addView(t);
    }

    private void button(String title, boolean primary, Runnable action) {
        Button b = new Button(this);
        b.setAllCaps(false);
        b.setText(title);
        b.setTextSize(16);
        b.setMinHeight(dp(54));
        b.setTextColor(primary ? DARK : INK);
        GradientDrawable fill = new GradientDrawable();
        fill.setColor(primary ? MINT : 0xff2b3049);
        fill.setCornerRadius(dp(18));
        b.setBackground(fill);
        b.setFilterTouchesWhenObscured(true);
        b.setOnClickListener(v -> action.run());
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2);
        lp.topMargin = dp(12);
        stack.addView(b, lp);
    }

    private void home(String message) {
        closePanel();
        String saved = Target.hubOrigin(local.getString("origin", null));
        ScrollView scroll = new ScrollView(this);
        scroll.setFillViewport(true);
        scroll.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,
            new int[]{0xff29234b, DARK, 0xff0b242b}));
        stack = new LinearLayout(this);
        stack.setGravity(Gravity.CENTER_VERTICAL);
        stack.setOrientation(LinearLayout.VERTICAL);
        stack.setPadding(dp(24), dp(28), dp(24), dp(28));
        scroll.addView(stack, new ScrollView.LayoutParams(-1, -2));
        ImageView ring = new ImageView(this);
        ring.setImageResource(getApplicationInfo().icon);
        stack.addView(ring, dp(74), dp(74));
        text("LUMA     /     HUB", 14, 0xffbeafff);
        text(saved == null ? "Conecta tu PC" : "Tu centro de juego", 32, INK);
        if (!message.isEmpty()) text(message, 16, 0xffffcf93);
        text(saved == null ? "En tu PC abre Luma → Conectar móvil. Usa la misma Wi-Fi y verifica el certificado de la PC en Android."
            : "PC guardada   ·   " + Uri.parse(saved).getHost(), 16, MUTED);
        Target cached = Target.forHub(saved, local.getString("panelTarget", null));
        Target manual = Target.parse(local.getString("target", null));
        if (cached != null) button("Encender mi PC", true, () -> wake(cached));
        if (manual != null && (cached == null || !cached.link().equals(manual.link()))) {
            button("Encender equipo guardado · " + manual.mac, cached == null, () -> wake(manual));
        }
        if (saved != null) button("Volver a conectar", cached == null, () -> open(saved, null));
        button("Escanear QR", saved == null, () -> open(SCAN, null));
        button("Ingresar IP de la PC", false, this::enterHost);
        if (saved != null) button("Olvidar este panel", false, () -> {
            prompt = new AlertDialog.Builder(this).setTitle("¿Olvidar el panel?")
                .setMessage("Se eliminarán el acceso local y los datos de encendido de este panel. Para revocar permisos, usa Luma en la PC.")
                .setNegativeButton("Cancelar", null).setPositiveButton("Olvidar", (d, i) -> {
                    SharedPreferences.Editor edit = local.edit().remove("origin").remove("panelTarget");
                    if (manual != null && cached != null && cached.link().equals(manual.link())) edit.remove("target");
                    edit.apply();
                    WebStorage.getInstance().deleteAllData();
                    CookieManager.getInstance().removeAllCookies(null);
                    home("Panel olvidado.");
                }).show();
        });
        text("El encendido necesita Wake-on-LAN y la misma red Wi-Fi privada /24 que la PC.", 14, MUTED);
        present(scroll);
    }

    private void enterHost() {
        EditText field = new EditText(this);
        field.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI);
        field.setSingleLine(true);
        field.setHint("192.168.1.25");
        field.setPadding(dp(24), dp(16), dp(24), dp(16));
        prompt = new AlertDialog.Builder(this).setTitle("Dirección de Luma")
            .setMessage("Escribe la IP privada que muestra la PC. Luma usará HTTPS en el puerto 8787.")
            .setView(field).setNegativeButton("Cancelar", null).setPositiveButton("Conectar", null).show();
        Button go = prompt.getButton(AlertDialog.BUTTON_POSITIVE);
        go.setFilterTouchesWhenObscured(true);
        go.setOnClickListener(v -> {
            String host = Target.hubOrigin(field.getText().toString());
            if (host == null) { field.setError("Usa una IP privada válida"); return; }
            prompt.dismiss();
            open(host, null);
        });
    }

    private void offerQr(String code) {
        String host = Target.qrOrigin(code);
        home("");
        if (host == null) return;
        prompt = new AlertDialog.Builder(this).setTitle("¿Conectar a esta PC?")
            .setMessage(host + "\n\nComprueba la dirección en Luma y acepta solo si coincide con la de tu PC.")
            .setNegativeButton("Cancelar", null).setPositiveButton("Conectar", (d, i) -> open(host, code)).show();
        prompt.getButton(AlertDialog.BUTTON_POSITIVE).setFilterTouchesWhenObscured(true);
    }

    private void wake(Target selected) {
        Intent intent = new Intent(this, WakeActivity.class);
        intent.setAction(Intent.ACTION_VIEW);
        intent.setData(Uri.parse(selected.link()));
        startActivity(intent);
    }

    private static WebResourceResponse deny() {
        return new WebResourceResponse("text/plain", "UTF-8", 403, "Forbidden", Collections.emptyMap(),
            new ByteArrayInputStream(new byte[0]));
    }

    // Only this exact synthetic origin is served from the APK. No file://, content://,
    // WebView JS interface or third-party intents are necessary.
    private WebResourceResponse asset(String url) {
        String name;
        if (url.equals(SCAN + "/")) name = "scan.html";
        else if (url.equals(SCAN + "/scan.js")) name = "scan.js";
        else if (url.equals(SCAN + "/jsQR.js")) name = "jsQR.js";
        else return deny();
        try {
            return new WebResourceResponse(name.endsWith(".js") ? "text/javascript" : "text/html",
                "UTF-8", getAssets().open(name));
        } catch (IOException e) { return deny(); }
    }

    private static void restrictWorkers(String host) {
        ServiceWorkerController c = ServiceWorkerController.getInstance();
        c.getServiceWorkerWebSettings().setAllowContentAccess(false);
        c.getServiceWorkerWebSettings().setAllowFileAccess(false);
        c.setServiceWorkerClient(new ServiceWorkerClient() {
            @Override public WebResourceResponse shouldInterceptRequest(WebResourceRequest req) {
                return Target.sameOrigin(host, req.getUrl().toString()) ? null : deny();
            }
        });
    }

    private boolean trusted(String host, String url) {
        return SCAN.equals(host) ? (SCAN + "/").equals(url) : Target.sameOrigin(host, url);
    }

    @SuppressLint("SetJavaScriptEnabled") // Required for both the APK scanner and the selected local panel.
    private void open(String host, String qr) {
        closePanel();
        final boolean scanner = SCAN.equals(host);
        if (!scanner && !Target.sameOrigin(host, host)) return;
        origin = host;
        restrictWorkers(host);
        final WebView view = new WebView(this);
        panel = view;
        FrameLayout screen = new FrameLayout(this);
        screen.addView(view, new FrameLayout.LayoutParams(-1, -1));
        LinearLayout loading = new LinearLayout(this);
        loading.setOrientation(LinearLayout.VERTICAL);
        loading.setBackgroundColor(DARK);
        loading.setGravity(Gravity.CENTER);
        loading.setClickable(true);
        screen.addView(loading, new FrameLayout.LayoutParams(-1, -1));
        ProgressBar spinner = new ProgressBar(this);
        spinner.setIndeterminateTintList(android.content.res.ColorStateList.valueOf(MINT));
        loading.addView(spinner, dp(40), dp(40));
        TextView status = new TextView(this);
        status.setText(scanner ? "Preparando el lector…" : "Conectando con tu PC…");
        status.setTextColor(INK);
        status.setTextSize(19);
        status.setPadding(dp(16), dp(18), dp(16), dp(18));
        loading.addView(status);
        Button cancel = new Button(this);
        cancel.setText("Volver al inicio");
        cancel.setAllCaps(false);
        cancel.setOnClickListener(v -> home(""));
        loading.addView(cancel);
        view.setBackgroundColor(DARK);
        view.setSaveEnabled(false);
        WebSettings settings = view.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(!scanner);
        settings.setAllowContentAccess(false);
        settings.setAllowFileAccess(false);
        settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        settings.setJavaScriptCanOpenWindowsAutomatically(false);
        settings.setUserAgentString(settings.getUserAgentString() + " LumaHubAndroid/1.2");
        CookieManager.getInstance().setAcceptThirdPartyCookies(view, false);
        view.setWebViewClient(new WebViewClient() {
            @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest req) {
                String url = req.getUrl().toString();
                if (scanner) return asset(url);
                return Target.sameOrigin(host, url) ? null : deny();
            }
            @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest req) {
                String url = req.getUrl().toString();
                if (panel != v || scanner) return true;
                if (Target.sameOrigin(host, url)) return false;
                if (req.isForMainFrame() && req.hasGesture() && trusted(host, v.getUrl())) {
                    Target selected = Target.forHub(host, url);
                    if (selected != null) wake(selected);
                    else Toast.makeText(HubActivity.this, "Abre solo la dirección de tu PC. Para cambiarla, vuelve al inicio.", Toast.LENGTH_LONG).show();
                }
                return true;
            }
            @Override public void onPageStarted(WebView v, String url, android.graphics.Bitmap icon) {
                if (panel == v && !trusted(host, url)) home("Se bloqueó un cambio de dirección.");
            }
            @Override public void onReceivedSslError(WebView v, SslErrorHandler h, SslError error) {
                h.cancel();
                if (panel == v) home("No se pudo verificar el certificado. Compara la huella con Luma en la PC y configura la confianza en Android antes de continuar.");
            }
            @Override public void onReceivedError(WebView v, WebResourceRequest req, WebResourceError error) {
                if (panel == v && req.isForMainFrame()) home("La PC no responde. Comprueba la Wi-Fi y que Luma esté disponible.");
            }
            @Override public void onReceivedHttpError(WebView v, WebResourceRequest req, WebResourceResponse res) {
                if (panel == v && req.isForMainFrame()) home("El panel no está disponible. Revisa Luma en la PC.");
            }
            @Override public void onPageFinished(WebView v, String url) {
                if (v != panel || !trusted(host, url)) return;
                waiting = false;
                screen.removeView(loading);
                if (!scanner) {
                    if (!host.equals(local.getString("origin", null))) {
                        local.edit().putString("origin", host).remove("panelTarget").apply();
                    }
                    v.clearHistory();
                }
                watch();
            }
        });
        view.setWebChromeClient(new WebChromeClient() {
            @Override public void onPermissionRequest(PermissionRequest request) {
                if (view != panel || pending != null || !cameraAllowed(request)) { request.deny(); return; }
                pending = request;
                if (checkSelfPermission(Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED) {
                    answerCamera(true);
                } else requestPermissions(new String[]{Manifest.permission.CAMERA}, CAMERA);
            }
            @Override public void onPermissionRequestCanceled(PermissionRequest req) {
                if (pending == req) pending = null;
            }
        });
        present(screen);
        waiting = true;
        view.loadUrl(qr != null && host.equals(Target.qrOrigin(qr)) ? qr : host + "/");
        view.postDelayed(() -> {
            if (view == panel && waiting) home("La PC tarda en responder. Puedes volver a intentarlo.");
        }, 12000);
    }

    private boolean cameraAllowed(PermissionRequest req) {
        String site = req.getOrigin().toString();
        return active && panel != null && trusted(origin, panel.getUrl())
            && (origin.equals(site) || (origin + "/").equals(site))
            && req.getResources().length == 1
            && PermissionRequest.RESOURCE_VIDEO_CAPTURE.equals(req.getResources()[0]);
    }

    private void answerCamera(boolean grant) {
        PermissionRequest req = pending;
        pending = null;
        if (req == null) return;
        if (grant && cameraAllowed(req)) req.grant(new String[]{PermissionRequest.RESOURCE_VIDEO_CAPTURE});
        else req.deny();
    }

    @Override public void onRequestPermissionsResult(int id, String[] names, int[] results) {
        super.onRequestPermissionsResult(id, names, results);
        if (id == CAMERA) answerCamera(results.length == 1 && results[0] == PackageManager.PERMISSION_GRANTED);
    }

    // Read only the same destination the PWA saves for offline use, including
    // its opt-out. JavaScript cannot invoke native code or trigger a packet.
    private void watch() {
        WebView v = panel;
        if (!active || v == null || polling || waiting || !trusted(origin, v.getUrl())) return;
        boolean scanner = SCAN.equals(origin);
        String js = scanner ? "window.scanResult || null"
            : "typeof Wake120 === 'undefined' ? null : Wake120.link(Wake120.read())";
        polling = true;
        v.evaluateJavascript(js, result -> {
            if (v != panel) return;
            if (!active || !trusted(origin, v.getUrl())) { polling = false; return; }
            Object value = null;
            if (result != null && result.length() <= 200) {
                try { value = new JSONTokener(result).nextValue(); } catch (JSONException ignored) { }
            }
            if (value instanceof String) {
                if (scanner) { offerQr((String) value); return; }
                Target selected = Target.forHub(origin, (String) value);
                String old = local.getString("panelTarget", null);
                if (selected == null && old != null) local.edit().remove("panelTarget").apply();
                if (selected != null && !selected.link().equals(old)) {
                    local.edit().putString("panelTarget", selected.link()).apply();
                }
            }
            v.postDelayed(() -> {
                if (v == panel) { polling = false; watch(); }
            }, scanner ? 240 : 3500);
        });
    }

    private void closePanel() {
        if (panel == null) return;
        WebView old = panel;
        panel = null;
        answerCamera(false);
        origin = null;
        polling = false;
        waiting = false;
        restrictWorkers(null);
        old.stopLoading();
        if (old.getParent() instanceof ViewGroup) ((ViewGroup) old.getParent()).removeView(old);
        new android.os.Handler(android.os.Looper.getMainLooper()).post(old::destroy);
    }

    @Override protected void onResume() {
        super.onResume();
        active = true;
        if (panel != null) { panel.onResume(); watch(); }
    }

    @Override protected void onPause() {
        if (panel != null) panel.onPause();
        super.onPause();
    }

    @Override protected void onStop() {
        active = false;
        answerCamera(false);
        if (SCAN.equals(origin)) home("");
        else if (panel != null) panel.evaluateJavascript("if(typeof LinkHub!=='undefined')LinkHub.background()", null);
        super.onStop();
    }

    @Override public void onBackPressed() {
        if (panel == null) super.onBackPressed();
        else home("");
    }

    @Override protected void onDestroy() {
        if (prompt != null) prompt.dismiss();
        closePanel();
        super.onDestroy();
    }
}
