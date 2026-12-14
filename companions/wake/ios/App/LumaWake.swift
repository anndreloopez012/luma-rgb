import SwiftUI
import UIKit

@main
struct LumaWake: App {
    var body: some Scene {
        WindowGroup { WakeView().preferredColorScheme(.dark) }
    }
}

private struct WakeView: View {
    @AppStorage("target") private var stored = ""
    @State private var target: WakeTarget?
    @State private var proposed: WakeTarget?
    @State private var remember = false
    @State private var busy = false
    @State private var invalid = false
    @State private var loaded = false
    @State private var feedback = ""
    @State private var confirming = false
    @Environment(\.scenePhase) private var phase

    private let mint = Color(red: 0.40, green: 0.93, blue: 0.78)
    private let purple = Color(red: 0.73, green: 0.68, blue: 1)

    var body: some View {
        ZStack {
            LinearGradient(colors: [
                Color(red: 0.15, green: 0.13, blue: 0.25),
                Color(red: 0.05, green: 0.06, blue: 0.12),
                Color(red: 0.04, green: 0.12, blue: 0.15)
            ], startPoint: .topLeading, endPoint: .bottomTrailing).ignoresSafeArea()
            ScrollView {
                VStack(alignment: .leading, spacing: 18) {
                    Image(systemName: "power")
                        .font(.system(size: 42, weight: .medium))
                        .foregroundStyle(mint)
                        .padding(18)
                        .background(purple.opacity(0.13), in: Circle())
                        .accessibilityHidden(true)
                    Text("LUMA    /    WAKE").font(.caption.bold()).tracking(1.6).foregroundStyle(purple)
                    Text(target == nil ? "Prepara tu PC" : "Enciende tu PC")
                        .font(.largeTitle.bold()).accessibilityAddTraits(.isHeader)
                    if let target {
                        Text("Comprueba estos datos con los de Luma Hub antes de enviar la señal.")
                            .foregroundStyle(.secondary)
                        VStack(alignment: .leading, spacing: 12) {
                            Text("TARJETA DE RED").font(.caption.bold()).foregroundStyle(purple)
                            Text(target.mac).font(.system(.title3, design: .monospaced))
                            Divider()
                            Text("DIFUSIÓN LOCAL   /   UDP 9").font(.caption.bold()).foregroundStyle(purple)
                            Text(target.broadcast).font(.title3.monospacedDigit())
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(20).background(.thinMaterial, in: RoundedRectangle(cornerRadius: 22))
                        Toggle("Recordar en este teléfono", isOn: $remember).tint(mint).disabled(busy)
                        Button {
                            proposed = target
                            confirming = true
                        } label: {
                            Label(busy ? "Comprobando Wi-Fi…" : "Encender mi PC", systemImage: "power")
                                .font(.headline).frame(maxWidth: .infinity).padding(.vertical, 10)
                        }
                        .buttonStyle(.borderedProminent).tint(mint).foregroundStyle(Color.black).disabled(busy)
                        Text(feedback.isEmpty ? "Solo se enviará una señal en tu Wi-Fi. No se modifica el router." : feedback)
                            .font(.callout).foregroundStyle(.secondary)
                    } else {
                        if invalid { Text("Destino no válido. No se envió nada.").foregroundStyle(mint) }
                        Text("Abre Luma Hub con la PC encendida y el permiso de Energía. En Deck pulsa Encender y luego Encender con Luma. Cuando la PC esté apagada, usa Encender mi PC en la pantalla de reconexión.")
                        Text("Necesitas Wake-on-LAN activo y estar en la misma Wi-Fi que tu PC.").foregroundStyle(.secondary)
                    }
                    if !stored.isEmpty {
                        Button("Olvidar equipo guardado") {
                            stored = ""
                            target = nil
                            invalid = false
                            remember = false
                        }.disabled(busy).tint(purple)
                    }
                }
                .frame(maxWidth: 480, alignment: .leading).padding(24)
                .frame(maxWidth: .infinity)
            }
        }
        .onAppear {
            if !loaded && !stored.isEmpty { prepare(stored) }
            loaded = true
        }
        .onOpenURL { url in
            loaded = true
            prepare(url.absoluteString)
        }
        .onChange(of: phase) { value in
            if value != .active { confirming = false; proposed = nil }
        }
        .alert("¿Enviar la señal?", isPresented: $confirming, presenting: proposed) { item in
            Button("Cancelar", role: .cancel) {}
            Button("Enviar ahora") {
                guard !busy, target == item, phase == .active else { return }
                busy = true
                let keep = remember
                WifiSender.send(item) { success in
                    busy = false
                    guard item == target else { return }
                    if success {
                        if keep { stored = item.link }
                        else if stored == item.link { stored = "" }
                        feedback = "Señal enviada. Vuelve a Luma Hub para comprobar si la PC responde."
                    } else {
                        feedback = "Sin envío. Verifica el permiso de red local y la misma Wi-Fi privada /24. Si acabas de autorizarla, reintenta."
                    }
                    UIAccessibility.post(notification: .announcement, argument: feedback)
                }
            }
        } message: { item in
            Text("Equipo \(item.mac)\nDifusión \(item.broadcast)\nPuerto UDP 9\n\nContinúa solo si reconoces este equipo y esta red.")
        }
    }

    private func prepare(_ link: String) {
        confirming = false
        proposed = nil
        target = WakeTarget(link)
        invalid = target == nil
        remember = target?.link == stored
        feedback = ""
    }
}
