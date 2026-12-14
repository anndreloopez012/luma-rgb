import SwiftUI
import UIKit
import VisionKit
import WebKit
import AVFoundation

@main
struct LumaWake: App {
    var body: some Scene {
        WindowGroup { WakeView().preferredColorScheme(.dark) }
    }
}

private struct WakeView: View {
    @AppStorage("target") private var stored = ""
    @AppStorage("hubIP") private var savedIP = ""
    @State private var address = ""
    @State private var panel: HubSession?
    @State private var scanning = false
    @State private var pairing: HubPairing?
    @State private var hint = ""
    @State private var loading = false
    @State private var forgetting = false
    @State private var showWakeFirst = false
    @State private var target: WakeTarget?
    @State private var proposed: WakeTarget?
    @State private var busy = false
    @State private var invalid = false
    @State private var loaded = false
    @State private var feedback = ""
    @State private var confirming = false
    @Environment(\.scenePhase) private var phase

    private let mint = Color(red: 0.40, green: 0.93, blue: 0.78)
    private let purple = Color(red: 0.73, green: 0.68, blue: 1)

    private var connection: some View {
        VStack(alignment: .leading, spacing: 16) {
            HStack(spacing: 14) {
                Circle().stroke(AngularGradient(colors: [mint, purple, .pink, purple, mint],
                                               center: .center), lineWidth: 6)
                    .frame(width: 36, height: 36).padding(4).accessibilityHidden(true)
                VStack(alignment: .leading) {
                    Text("Luma Hub").font(.largeTitle.bold()).accessibilityAddTraits(.isHeader)
                    Text("TU PC  /  RED LOCAL").font(.caption.bold()).tracking(1).foregroundStyle(purple)
                }
            }
            if !hint.isEmpty { Text(hint).font(.callout).foregroundStyle(mint) }
            Button(action: scan) {
                Label(savedIP.isEmpty ? "Escanear QR de Luma" : "Vincular con QR", systemImage: "qrcode.viewfinder")
                    .font(.headline).frame(maxWidth: .infinity).padding(.vertical, 8)
            }
            .buttonStyle(.bordered).tint(purple).disabled(busy)
            VStack(alignment: .leading, spacing: 10) {
                Text("DIRECCIÓN DE LA PC").font(.caption.bold()).foregroundStyle(purple)
                HStack {
                    TextField("IP privada", text: $address)
                        .keyboardType(.numbersAndPunctuation).autocorrectionDisabled()
                        .textInputAutocapitalization(.never).font(.body.monospacedDigit())
                        .submitLabel(.go).onSubmit(openSaved)
                    Text("8787").font(.callout.monospacedDigit()).foregroundStyle(.secondary)
                }
                .padding(14).background(.thinMaterial, in: RoundedRectangle(cornerRadius: 14))
                Button(action: openSaved) {
                    Label("Abrir panel", systemImage: "rectangle.grid.2x2")
                        .font(.headline).frame(maxWidth: .infinity).padding(.vertical, 9)
                }
                .buttonStyle(.borderedProminent).tint(mint).foregroundStyle(Color.black)
                .disabled(busy || HubEndpoint(address) == nil)
                Text("Se recuerda la IP al conectar. Usa solo la red y el certificado de tu PC.")
                    .font(.footnote).foregroundStyle(.secondary)
            }
        }
    }

    private func scan() {
        guard DataScannerViewController.isSupported else {
            hint = "Introduce la IP y usa el lector QR del panel en este iPhone."
            return
        }
        AVCaptureDevice.requestAccess(for: .video) { granted in
            DispatchQueue.main.async {
                guard granted, DataScannerViewController.isAvailable else {
                    hint = "Comprueba el permiso de cámara en Ajustes o introduce la IP."
                    return
                }
                guard panel == nil && !busy && !confirming else { return }
                hint = "En la PC, abre Luma → Conectar móvil y centra el QR."
                scanning = true
            }
        }
    }

    private var scanView: some View {
        VStack(spacing: 16) {
            if let pairing {
                Text("¿Conectar a esta PC?").font(.title.bold())
                Text(pairing.endpoint.ip).font(.title2.monospacedDigit()).foregroundStyle(mint)
                Text("Comprueba que la IP coincide con la de Luma en tu PC. El código se usa una sola vez.")
                Button("Conectar") {
                    open(HubSession(endpoint: pairing.endpoint, url: pairing.url))
                }.buttonStyle(.borderedProminent).tint(mint).foregroundStyle(Color.black)
            } else {
                Text(hint).font(.headline)
                HubScanner(found: { pairing = $0 }, hint: { hint = $0 })
                    .clipShape(RoundedRectangle(cornerRadius: 24))
            }
            Button("Cancelar") { scanning = false; pairing = nil; hint = "" }.tint(purple).frame(minHeight: 44)
        }.padding(20)
    }

    private func openSaved() {
        guard !busy, let endpoint = HubEndpoint(address), let url = URL(string: endpoint.root) else { return }
        open(HubSession(endpoint: endpoint, url: url))
    }

    private func open(_ session: HubSession) {
        address = session.endpoint.ip
        showWakeFirst = false
        hint = ""
        pairing = nil
        scanning = false
        loading = true
        panel = session
    }

    private func hub(_ session: HubSession) -> some View {
        VStack(spacing: 0) {
            HStack {
                Button { panel = nil } label: {
                    Label("Inicio", systemImage: "chevron.left").frame(minHeight: 44)
                }.tint(mint)
                Spacer()
                if loading { ProgressView().accessibilityLabel("Conectando") }
                Text(session.endpoint.ip).font(.caption.monospacedDigit()).foregroundStyle(.secondary)
            }.padding(.horizontal, 16)
            HubPanel(session: session, connected: {
                guard panel?.id == session.id else { return }
                if !savedIP.isEmpty && savedIP != session.endpoint.ip {
                    stored = ""
                    target = nil
                }
                savedIP = session.endpoint.ip
                loading = false
            }, finish: { item, message in
                guard panel?.id == session.id else { return }
                panel = nil
                hint = message
                if let item {
                    prepare(item.link)
                    showWakeFirst = true
                }
            })
        }
    }

    var body: some View {
        ZStack {
            LinearGradient(colors: [
                Color(red: 0.15, green: 0.13, blue: 0.25),
                Color(red: 0.05, green: 0.06, blue: 0.12),
                Color(red: 0.04, green: 0.12, blue: 0.15)
            ], startPoint: .topLeading, endPoint: .bottomTrailing).ignoresSafeArea()
            if let panel {
                hub(panel)
            } else if scanning {
                scanView
            } else {
                home
            }
        }
        .onAppear {
            if !loaded {
                address = savedIP
                if !stored.isEmpty { prepare(stored) }
            }
            loaded = true
        }
        .onOpenURL { url in
            guard !busy else { return }
            panel = nil
            scanning = false
            pairing = nil
            address = savedIP
            loaded = true
            prepare(url.absoluteString)
            showWakeFirst = true
        }
        .onChange(of: phase) { value in
            if value != .active { confirming = false; proposed = nil }
            if value == .background { pairing = nil; scanning = false }
        }
        .alert("¿Olvidar la PC?", isPresented: $forgetting) {
            Button("Cancelar", role: .cancel) {}
            Button("Olvidar", role: .destructive) {
                savedIP = ""
                showWakeFirst = false
                address = ""
                stored = ""
                target = nil
                hint = ""
                invalid = false
                busy = true
                WKWebsiteDataStore.default().removeData(ofTypes: WKWebsiteDataStore.allWebsiteDataTypes(),
                                                        modifiedSince: .distantPast) { busy = false }
            }
        } message: {
            Text("Se borrarán las direcciones guardadas y los datos del panel de esta app. Para volver a entrar tendrás que vincular tu teléfono.")
        }
        .alert("¿Enviar la señal?", isPresented: $confirming, presenting: proposed) { item in
            Button("Cancelar", role: .cancel) {}
            Button("Enviar ahora") {
                guard !busy, target == item, phase == .active else { return }
                busy = true
                WifiSender.send(item) { success in
                    busy = false
                    guard item == target else { return }
                    feedback = success
                        ? "Señal enviada. Espera a que Windows inicie y pulsa Abrir panel."
                        : "Sin envío. Verifica el permiso de red local y la misma Wi-Fi privada /24. Si acabas de autorizarla, reintenta."
                    UIAccessibility.post(notification: .announcement, argument: feedback)
                }
            }
        } message: { item in
            Text("Equipo \(item.mac)\nDifusión \(item.broadcast)\nPuerto UDP 9\n\nContinúa solo si reconoces este equipo y esta red.")
        }
    }

    private var home: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 18) {
                if !showWakeFirst { connection; Divider() }
                Label("Encendido por Wi-Fi", systemImage: "power")
                    .font(.title2.bold()).accessibilityAddTraits(.isHeader)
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
                    Toggle("Recordar para encender sin conexión", isOn: Binding(
                        get: { stored == target.link },
                        set: { keep in
                            stored = keep ? target.link : ""
                            feedback = keep ? "Listo para usar con la PC apagada. No se ha enviado ninguna señal." : ""
                        }
                    )).tint(mint).disabled(busy)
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
                    Text("Con la PC encendida y el permiso de Energía, entra al Deck y pulsa Encender → Preparar encendido. Activa Recordar para poder encenderla desde aquí.")
                    Text("Necesitas Wake-on-LAN activo y estar en la misma Wi-Fi que tu PC.").foregroundStyle(.secondary)
                }
                if showWakeFirst { Divider(); connection }
                if !stored.isEmpty || !savedIP.isEmpty {
                    Button("Olvidar PC y datos del panel") { forgetting = true }.disabled(busy).tint(purple)
                }
            }
            .frame(maxWidth: 480, alignment: .leading).padding(24)
            .frame(maxWidth: .infinity)
        }
    }

    private func prepare(_ link: String) {
        confirming = false
        proposed = nil
        target = WakeTarget(link)
        invalid = target == nil
        feedback = ""
    }
}
