import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../core/i18n/app_language.dart';
import '../../core/live/live_refresh.dart';
import '../../core/theme/app_theme.dart';
import 'documents_service.dart';

/// The teacher's own national ID and certificates (uploaded by the school, view only)
class DocumentsScreen extends StatefulWidget {
  const DocumentsScreen({
    super.key,
    this.service = DocumentsService.instance,
    this.onSessionExpired,
  });

  final DocumentsService service;
  final VoidCallback? onSessionExpired;

  @override
  State<DocumentsScreen> createState() => _DocumentsScreenState();
}

class _DocumentsScreenState extends State<DocumentsScreen> with LiveRefreshMixin {
  List<TeacherDocument>? _documents;
  String? _error;

  /// Documents the school adds or replaces show without refreshing
  @override
  Future<void> onLiveRefresh() => _load();

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final documents = await widget.service.getMine();
      if (!mounted) return;
      setState(() {
        _documents = documents;
        _error = null;
      });
    } on DocumentsException catch (e) {
      if (!mounted) return;
      if (e.sessionExpired && widget.onSessionExpired != null) {
        widget.onSessionExpired!();
        return;
      }
      setState(() => _error = e.message);
    }
  }

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    final documents = _documents;
    final nationalId = documents?.where((d) => d.kind == DocumentKind.nationalId).firstOrNull;
    final certificates = [...?documents?.where((d) => d.kind == DocumentKind.certificate)];
    final Widget body;
    if (documents == null && _error == null) {
      body = const Center(child: CircularProgressIndicator());
    } else {
      body = RefreshIndicator(
        onRefresh: _load,
        child: ListView(
          physics: const AlwaysScrollableScrollPhysics(),
          padding: const EdgeInsets.all(16),
          children: [
            // After a failed refresh the documents already loaded stay on the page
            if (documents == null) ...[
              const SizedBox(height: 60),
              Icon(Icons.cloud_off_rounded, size: 48, color: palette.muted),
              const SizedBox(height: 12),
              Text(_error!, textAlign: TextAlign.center, style: TextStyle(color: palette.ink)),
              Center(child: TextButton(onPressed: _load, child: Text(tr('إعادة المحاولة', 'Try again')))),
            ] else ...[
              _card('national-id', nationalId, Icons.badge_rounded, tr('بطاقة الهوية', 'National ID')),
              Padding(
                padding: const EdgeInsets.only(top: 4, bottom: 10),
                child: Text(
                  tr('الشهادات', 'Certificates'),
                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: palette.ink),
                ),
              ),
              if (certificates.isEmpty)
                Text(tr('لم ترفع المدرسة شهادات بعد', 'No certificates uploaded by the school yet'),
                    style: TextStyle(color: palette.muted)),
              for (final c in certificates)
                _card(c.id, c, Icons.workspace_premium_rounded, c.title.isEmpty ? tr('شهادة', 'Certificate') : c.title),
            ],
          ],
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(tr('مستنداتي', 'My documents'), style: const TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
      ),
      body: body,
    );
  }

  Widget _card(String key, TeacherDocument? document, IconData icon, String title) {
    final palette = context.palette;
    return Card(
      key: ValueKey('document-$key'),
      elevation: 0,
      color: palette.card,
      margin: const EdgeInsets.only(bottom: 14),
      clipBehavior: Clip.antiAlias,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18), side: BorderSide(color: palette.line)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ListTile(
            leading: Icon(icon, color: AppTheme.blue),
            title: Text(title, style: TextStyle(fontWeight: FontWeight.bold, color: palette.ink)),
            subtitle: document == null
                ? Text(tr('لم ترفعه المدرسة بعد', 'Not uploaded by the school yet'), style: TextStyle(color: palette.muted))
                : null,
          ),
          if (document != null && document.isPdf)
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
              child: _PdfButton(document: document, service: widget.service),
            )
          else if (document != null)
            // A replaced file has another version, so its picture is loaded again
            _DocumentImage(key: ValueKey(document.version), document: document, title: title, service: widget.service),
        ],
      ),
    );
  }
}

/// Opens the PDF in the phone's browser / viewer with a link that only works for two minutes
class _PdfButton extends StatefulWidget {
  const _PdfButton({required this.document, required this.service});

  final TeacherDocument document;
  final DocumentsService service;

  @override
  State<_PdfButton> createState() => _PdfButtonState();
}

class _PdfButtonState extends State<_PdfButton> {
  bool _opening = false;

  Future<void> _open() async {
    setState(() => _opening = true);
    var message = tr('تعذر فتح المستند.', 'The document could not be opened.');
    var opened = false;
    try {
      final link = await widget.service.createLink(widget.document);
      opened = await launchUrl(link, mode: LaunchMode.externalApplication);
    } on DocumentsException catch (e) {
      message = e.message;
    } catch (_) {
      // No app can open it
    }
    if (!mounted) return;
    setState(() => _opening = false);
    if (!opened) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(message)));
  }

  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
        onPressed: _opening ? null : _open,
        icon: _opening
            ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2))
            : const Icon(Icons.picture_as_pdf_rounded),
        label: Text(tr('فتح ملف PDF', 'Open PDF')),
      );
}

/// Downloads a picture with the parent's login; tap it to see it full screen and zoom
class _DocumentImage extends StatefulWidget {
  const _DocumentImage({super.key, required this.document, required this.title, required this.service});

  final TeacherDocument document;
  final String title;
  final DocumentsService service;

  @override
  State<_DocumentImage> createState() => _DocumentImageState();
}

class _DocumentImageState extends State<_DocumentImage> {
  late Future<Uint8List> _file = widget.service.getFile(widget.document);

  void _retry() {
    final file = widget.service.getFile(widget.document);
    setState(() => _file = file);
  }

  @override
  Widget build(BuildContext context) => SizedBox(
        height: 230,
        child: FutureBuilder<Uint8List>(
          future: _file,
          builder: (context, snapshot) {
            if (snapshot.connectionState != ConnectionState.done) {
              return const Center(child: CircularProgressIndicator());
            }
            final bytes = snapshot.data;
            if (bytes == null) {
              return Center(
                child: TextButton.icon(
                  onPressed: _retry,
                  icon: const Icon(Icons.refresh_rounded),
                  label: Text(tr('تعذر تحميل الصورة، أعد المحاولة', 'Could not load the picture. Try again')),
                ),
              );
            }
            return InkWell(
              onTap: () => Navigator.of(context).push(MaterialPageRoute(
                builder: (_) => _FullImage(bytes: bytes, title: widget.title),
              )),
              child: Image.memory(
                bytes,
                fit: BoxFit.contain,
                cacheHeight: (230 * MediaQuery.devicePixelRatioOf(context)).round(),
                errorBuilder: (_, __, ___) => const Center(child: Icon(Icons.broken_image_rounded, size: 40)),
              ),
            );
          },
        ),
      );
}

class _FullImage extends StatelessWidget {
  const _FullImage({required this.bytes, required this.title});

  final Uint8List bytes;
  final String title;

  @override
  Widget build(BuildContext context) => Scaffold(
        backgroundColor: Colors.black,
        appBar: AppBar(title: Text(title), backgroundColor: Colors.black, foregroundColor: Colors.white),
        body: SizedBox.expand(
          child: InteractiveViewer(maxScale: 6, child: Image.memory(bytes, fit: BoxFit.contain)),
        ),
      );
}
