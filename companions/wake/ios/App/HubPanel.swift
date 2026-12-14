import SwiftUI
import WebKit
import VisionKit
import Vision

struct HubSession: Identifiable {
    let id = UUID()
    let endpoint: HubEndpoint
    let url: URL
}

// One host per session. There are no script message handlers and no custom
// server trust decisions. Never infer a device or send UDP from page content.
struct HubPanel: UIViewRepresentable {
    let session: HubSession
    let connected: () -> Void
    let finish: (WakeTarget?, String) -> Void

    func makeCoordinator() -> Coordinator { Coordinator(self) }

    func makeUIView(context: Context) -> WKWebView {
        let configuration = WKWebViewConfiguration()
        configuration.applicationNameForUserAgent = "LumaHubIOS/1.0"
        configuration.allowsInlineMediaPlayback = true
        configuration.preferences.javaScriptCanOpenWindowsAutomatically = false
        let page = WKWebView(frame: .zero, configuration: configuration)
        page.navigationDelegate = context.coordinator
        page.uiDelegate = context.coordinator
        page.allowsLinkPreview = false
        page.isOpaque = false
        page.scrollView.contentInsetAdjustmentBehavior = .never
        let request = URLRequest(url: session.url, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 10)
        page.load(request)
        return page
    }

    func updateUIView(_ page: WKWebView, context: Context) {}

    static func dismantleUIView(_ page: WKWebView, coordinator: Coordinator) {
        page.navigationDelegate = nil
        page.uiDelegate = nil
        page.stopLoading()
    }

    @MainActor
    final class Coordinator: NSObject, WKNavigationDelegate, WKUIDelegate {
        private let panel: HubPanel
        private var endpoint: HubEndpoint { panel.session.endpoint }

        init(_ panel: HubPanel) { self.panel = panel }

        private func trusted(_ origin: WKSecurityOrigin) -> Bool {
            origin.protocol == "https" && origin.host == endpoint.ip && origin.port == 8787
        }

        private func trusted(_ frame: WKFrameInfo) -> Bool {
            frame.isMainFrame && trusted(frame.securityOrigin)
        }

        func webView(_ webView: WKWebView, didReceive challenge: URLAuthenticationChallenge,
                     completionHandler: @escaping (URLSession.AuthChallengeDisposition, URLCredential?) -> Void) {
            let space = challenge.protectionSpace
            let localTLS = space.authenticationMethod == NSURLAuthenticationMethodServerTrust &&
                space.host == endpoint.ip && space.port == 8787
            completionHandler(localTLS ? .performDefaultHandling : .cancelAuthenticationChallenge, nil)
        }

        func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction,
                     decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
            guard let url = action.request.url, action.targetFrame?.isMainFrame == true,
                  action.sourceFrame.isMainFrame, !action.shouldPerformDownload else {
                decisionHandler(.cancel)
                return
            }
            if endpoint.allows(url) && action.request.httpMethod == "GET" {
                decisionHandler(.allow)
                return
            }
            decisionHandler(.cancel)
            if action.navigationType == .linkActivated, trusted(action.sourceFrame),
               let target = endpoint.wake(url) {
                panel.finish(target, "")
            } else if url.scheme == "https" {
                panel.finish(nil, "Para cambiar de PC, escanea su QR en la pantalla de inicio.")
            }
        }

        func webView(_ webView: WKWebView, decidePolicyFor response: WKNavigationResponse,
                     decisionHandler: @escaping (WKNavigationResponsePolicy) -> Void) {
            guard response.isForMainFrame, let url = response.response.url,
                  endpoint.allows(url), response.canShowMIMEType,
                  response.response.mimeType == "text/html",
                  (response.response as? HTTPURLResponse)?.statusCode == 200 else {
                decisionHandler(.cancel)
                panel.finish(nil, "El equipo no ha devuelto una página válida de Luma.")
                return
            }
            decisionHandler(.allow)
        }

        func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) {
            if let url = webView.url, endpoint.allows(url) { panel.connected() }
        }

        func webView(_ webView: WKWebView, didFailProvisionalNavigation navigation: WKNavigation!,
                     withError error: Error) { failed(error) }

        func webView(_ webView: WKWebView, didFail navigation: WKNavigation!,
                     withError error: Error) { failed(error) }

        func webViewWebContentProcessDidTerminate(_ webView: WKWebView) {
            panel.finish(nil, "El panel se cerró. Vuelve a abrirlo.")
        }

        private func failed(_ error: Error) {
            let issue = error as NSError
            guard issue.code != NSURLErrorCancelled else { return }
            if issue.domain == NSURLErrorDomain && (-1206 ... -1200).contains(issue.code) {
                panel.finish(nil, "iOS no pudo verificar la conexión. Comprueba la IP y el certificado de Luma en tu PC.")
            } else {
                panel.finish(nil, "No se pudo abrir el panel. Revisa la Wi-Fi y el permiso de red local. Si la PC está apagada, puedes encenderla aquí.")
            }
        }

        func webView(_ webView: WKWebView, requestMediaCapturePermissionFor origin: WKSecurityOrigin,
                     initiatedByFrame frame: WKFrameInfo, type: WKMediaCaptureType,
                     decisionHandler: @escaping (WKPermissionDecision) -> Void) {
            decisionHandler(type == .camera && trusted(origin) && trusted(frame) ? .prompt : .deny)
        }

        // The web Deck and energy controls require an explicit confirm().
        func webView(_ webView: WKWebView, runJavaScriptConfirmPanelWithMessage message: String,
                     initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping (Bool) -> Void) {
            guard trusted(frame), let presenter = webView.window?.rootViewController else {
                completionHandler(false)
                return
            }
            var active = presenter
            while let next = active.presentedViewController { active = next }
            guard active.viewIfLoaded?.window != nil, !active.isBeingDismissed, !(active is UIAlertController) else {
                completionHandler(false)
                return
            }
            let alert = UIAlertController(title: "Luma · \(endpoint.ip)", message: message, preferredStyle: .alert)
            alert.addAction(UIAlertAction(title: "Cancelar", style: .cancel) { _ in completionHandler(false) })
            alert.addAction(UIAlertAction(title: "Continuar", style: .default) { _ in completionHandler(true) })
            active.present(alert, animated: true)
        }
    }
}

// Camera frames are processed on the phone. Only a canonical Luma pairing
// URL can leave this view and the user confirms its IP before navigation.
struct HubScanner: UIViewControllerRepresentable {
    let found: (HubPairing) -> Void
    let hint: (String) -> Void

    func makeCoordinator() -> Coordinator { Coordinator(self) }

    func makeUIViewController(context: Context) -> DataScannerViewController {
        let scanner = DataScannerViewController(
            recognizedDataTypes: [.barcode(symbologies: [.qr])],
            recognizesMultipleItems: false,
            isHighlightingEnabled: true
        )
        scanner.delegate = context.coordinator
        DispatchQueue.main.async {
            guard scanner.delegate != nil else { return }
            do { try scanner.startScanning() }
            catch { hint("No se pudo usar la cámara. Vuelve e introduce la IP del equipo.") }
        }
        return scanner
    }

    func updateUIViewController(_ scanner: DataScannerViewController, context: Context) {}

    static func dismantleUIViewController(_ scanner: DataScannerViewController, coordinator: Coordinator) {
        scanner.delegate = nil
        scanner.stopScanning()
    }

    @MainActor
    final class Coordinator: NSObject, DataScannerViewControllerDelegate {
        private let view: HubScanner
        private var complete = false

        init(_ view: HubScanner) { self.view = view }

        func dataScanner(_ scanner: DataScannerViewController, didAdd addedItems: [RecognizedItem],
                         allItems: [RecognizedItem]) {
            guard !complete else { return }
            for item in addedItems {
                guard case .barcode(let barcode) = item, let raw = barcode.payloadStringValue,
                      let pairing = HubPairing(raw) else {
                    view.hint("Este QR no es válido. Abre Conectar móvil en Luma.")
                    continue
                }
                complete = true
                scanner.stopScanning()
                view.found(pairing)
                return
            }
        }
    }
}
