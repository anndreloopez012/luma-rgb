package app.lumahub.wake;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.ConnectivityManager;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.CheckBox;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import java.io.IOException;

/** A link can only prepare this screen. Sending always requires a fresh tap in the dialog. */
public final class WakeActivity extends Activity {
    private static final int INK=0xfff2f3ff, MINT=0xff67edc8, MUTED=0xffc2c6df, VIOLET=0xffb9acff;
    private SharedPreferences local;
    private Target target;
    private LinearLayout stack;
    private TextView feedback;
    private CheckBox keep;
    private Button power;
    private AlertDialog alert;
    private boolean sending;

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        local = getSharedPreferences("wake", MODE_PRIVATE);
        show(getIntent());
    }

    @Override protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        if (alert != null) alert.dismiss();
        setIntent(intent);
        show(intent);
    }

    @Override protected void onStop() {
        if (alert != null) alert.dismiss();
        super.onStop();
    }

    private int dp(int v) { return Math.round(v * getResources().getDisplayMetrics().density); }

    private GradientDrawable surface(int color, int radius) {
        GradientDrawable fill = new GradientDrawable();
        fill.setColor(color);
        fill.setCornerRadius(dp(radius));
        return fill;
    }

    private TextView line(LinearLayout container, String value, int size, int color, boolean bold) {
        TextView t = new TextView(this);
        t.setText(value);
        t.setTextSize(size);
        t.setTextColor(color);
        t.setPadding(0, dp(5), 0, dp(5));
        if (bold) t.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        container.addView(t);
        return t;
    }

    private Button action(String title, int color, int ink, Runnable handler) {
        Button b = new Button(this);
        b.setText(title);
        b.setAllCaps(false);
        b.setMinHeight(dp(56));
        b.setTextSize(17);
        b.setTextColor(ink);
        b.setBackground(surface(color, 18));
        b.setFilterTouchesWhenObscured(true);
        b.setOnClickListener(view -> handler.run());
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2);
        lp.topMargin=dp(12);
        stack.addView(b, lp);
        return b;
    }

    @SuppressWarnings("deprecation")
    private void show(Intent intent) {
        String saved = local.getString("target", null);
        String incoming = intent.getDataString();
        boolean launcher = Intent.ACTION_MAIN.equals(intent.getAction()) && incoming == null;
        target = Target.parse(launcher ? saved : (Intent.ACTION_VIEW.equals(intent.getAction()) ? incoming : null));

        ScrollView root = new ScrollView(this);
        root.setFillViewport(true);
        root.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,
            new int[]{0xff24203f, 0xff0c101f, 0xff0b1c24}));
        root.setOnApplyWindowInsetsListener((view, insets) -> {
            view.setPadding(insets.getSystemWindowInsetLeft(), insets.getSystemWindowInsetTop(),
                insets.getSystemWindowInsetRight(), insets.getSystemWindowInsetBottom());
            return insets;
        });
        stack = new LinearLayout(this);
        stack.setOrientation(LinearLayout.VERTICAL);
        stack.setGravity(Gravity.CENTER_VERTICAL);
        stack.setPadding(dp(24),dp(32),dp(24),dp(32));
        root.addView(stack, new ScrollView.LayoutParams(-1,-2));
        TextView brand = line(stack, "LUMA     /     WAKE", 14, VIOLET, true);
        brand.setLetterSpacing(0.12f);
        brand.setCompoundDrawablesWithIntrinsicBounds(getApplicationInfo().icon,0,0,0);
        line(stack, target == null ? "Prepara tu PC" : "Enciende tu PC", 34, INK, true);
        if (target == null) {
            if (!launcher || saved != null) line(stack, "Destino no válido. No se envió nada.", 17, MINT, true);
            line(stack, "Abre Luma Hub con la PC encendida y el permiso de Energía. En Deck pulsa Encender y luego Encender con Luma. Cuando la PC esté apagada, usa Encender mi PC en la pantalla de reconexión.", 17, MUTED, false);
            line(stack, "Necesitas Wake-on-LAN activo y estar en la misma Wi-Fi que tu PC.", 16, MUTED, false);
        } else {
            line(stack, "Comprueba estos datos con los de Luma Hub antes de enviar la señal.", 16, MUTED, false);
            LinearLayout card = new LinearLayout(this);
            card.setOrientation(LinearLayout.VERTICAL);
            card.setPadding(dp(20),dp(16),dp(20),dp(16));
            card.setBackground(surface(0xff242941,22));
            LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,-2);
            lp.topMargin=dp(20);
            stack.addView(card, lp);
            line(card, "TARJETA DE RED", 12, VIOLET, true);
            line(card, target.mac, 21, INK, true).setTypeface(Typeface.MONOSPACE);
            line(card, "DIFUSIÓN LOCAL   /   UDP 9", 12, VIOLET, true);
            line(card, target.broadcast, 21, INK, true);
            keep = new CheckBox(this);
            keep.setText("Recordar en este teléfono");
            keep.setTextColor(INK);
            keep.setChecked(target.link().equals(saved));
            keep.setMinHeight(dp(56));
            stack.addView(keep);
            power = action("Encender mi PC", MINT, Color.rgb(12,30,38), this::confirm);
            power.setEnabled(!sending);
            feedback = line(stack, "Solo se enviará una señal en tu Wi-Fi. No se modifica el router.", 15, MUTED, false);
            feedback.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
        }
        if (saved != null) action("Olvidar equipo guardado", 0xff2d3046, INK, () -> {
            local.edit().remove("target").apply();
            Intent empty = new Intent(Intent.ACTION_MAIN);
            setIntent(empty);
            show(empty);
        });
        setContentView(root);
    }

    private void confirm() {
        if (target == null || sending) return;
        final Target selected = target;
        final boolean remember = keep.isChecked();
        alert = new AlertDialog.Builder(this)
            .setTitle("¿Enviar la señal?")
            .setMessage("Equipo " + selected.mac + "\nDifusión " + selected.broadcast + "\nPuerto UDP 9\n\nContinúa solo si reconoces este equipo y esta red.")
            .setNegativeButton("Cancelar", null)
            .setPositiveButton("Enviar ahora", (dialog, which) -> {
                if (selected != target || sending || isFinishing()) return;
                sending = true;
                power.setEnabled(false);
                feedback.setText("Comprobando la Wi-Fi…");
                ConnectivityManager manager = getSystemService(ConnectivityManager.class);
                new Thread(() -> {
                    boolean ok;
                    try { WifiSender.send(manager, selected); ok = true; }
                    catch (IOException | RuntimeException error) { ok = false; }
                    final boolean success = ok;
                    runOnUiThread(() -> {
                        sending = false;
                        if (isFinishing() || isDestroyed() || target == null) return;
                        power.setEnabled(true);
                        if (target != selected) return;
                        if (success) {
                            if (remember) local.edit().putString("target", selected.link()).apply();
                            else if (selected.link().equals(local.getString("target", null))) local.edit().remove("target").apply();
                            show(new Intent(Intent.ACTION_VIEW, android.net.Uri.parse(selected.link())));
                            if (target == null) return;
                            feedback.setText("Señal enviada. Vuelve a Luma Hub para comprobar si la PC responde.");
                            if (Intent.ACTION_VIEW.equals(getIntent().getAction())) {
                                action("Volver a la app anterior", VIOLET, 0xff151831, this::finish);
                            }
                        } else feedback.setText("Sin envío. Comprueba los permisos y la conexión a la misma Wi-Fi privada /24, sin VPN.");
                    });
                }, "LumaWake").start();
            }).show();
        alert.getButton(AlertDialog.BUTTON_POSITIVE).setFilterTouchesWhenObscured(true);
    }
}
