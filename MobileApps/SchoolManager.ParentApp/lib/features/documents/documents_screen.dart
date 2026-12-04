import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../core/auth/auth_service.dart';
import '../../core/i18n/app_language.dart';
import '../../core/live/live_refresh.dart';
import '../../core/theme/app_theme.dart';
import '../children/children_service.dart';
import '../school/school_info_service.dart';
import 'documents_service.dart';
import 'health_insurance.dart';
import 'health_insurance_card.dart';

/// The child's health insurance card, personal image and birth certificate, and the parent's national ID (added by
/// the school, view only)
class DocumentsScreen extends StatefulWidget {
  const DocumentsScreen({
    super.key,
    required this.child,
    this.service = DocumentsService.instance,
    this.loadSchoolInfo,
    this.onSessionExpired,
  });

  final Child child;
  final DocumentsService service;

  /// For the school's logo; defaults to the API (tests pass their own)
  final Future<SchoolInfo?> Function()? loadSchoolInfo;
  final VoidCallback? onSessionExpired;

  @override
  State<DocumentsScreen> createState() => _DocumentsScreenState();
}

class _DocumentsScreenState extends State<DocumentsScreen> with LiveRefreshMixin {
  List<FamilyDocument>? _documents;
  String? _error;

  // Health insurance: loaded on its own, so a problem with it does not hide the documents
  HealthInsurance? _insurance;
  bool _insuranceLoaded = false;
  bool _insuranceFailed = false;
  Uint8List? _logo;

  /// The personal image the card's photo was loaded for
  String? _photoVersion;

  /// Documents and insurance data the school adds or changes show without refreshing
  @override
  Future<void> onLiveRefresh() => _load();

  @override
  void initState() {
    super.initState();
    _load();
    _loadLogo();
  }

  Future<void> _load() => Future.wait([_loadDocuments(), _loadInsurance()]);

  /// Without it (none, or it could not be loaded) the card has no logo
  Future<void> _loadLogo() async {
    try {
      final school = await (widget.loadSchoolInfo ?? SchoolInfoService.instance.getSchoolInfo)();
      if (mounted) setState(() => _logo = school?.logo);
    } on SchoolInfoException {
      // No logo
    }
  }

  Future<void> _loadInsurance() async {
    if (_insuranceFailed) setState(() => _insuranceFailed = false);
    try {
      final insurance = await widget.service.getHealthInsurance(widget.child.id);
      if (!mounted) return;
      setState(() {
        _insurance = insurance;
        _insuranceLoaded = true;
      });
    } on DocumentsException {
      // An ended session is handled with the documents; after a failed refresh the loaded card stays
      if (mounted) setState(() => _insuranceFailed = !_insuranceLoaded);
    }
  }

  /// The card's photo is the child's personal image, from the pictures kept in memory for the avatars
  void _updatePhoto() {
    final version = _find(DocumentKind.personalImage)?.version;
    final missing = version != null && ChildPhotos.instance.of(widget.child.id) == null;
    if (version == _photoVersion && !missing) return;
    _photoVersion = version;
    ChildPhotos.instance.load();
  }

  Future<void> _loadDocuments() async {
    try {
      final documents = await widget.service.getMine();
      if (!mounted) return;
      setState(() {
        _documents = documents;
        _error = null;
      });
      _updatePhoto();
    } on DocumentsException catch (e) {
      if (!mounted) return;
      if (e.sessionExpired && widget.onSessionExpired != null) {
        widget.onSessionExpired!();
        return;
      }
      setState(() => _error = e.message);
    }
  }

  FamilyDocument? _find(DocumentKind kind) => _documents
      ?.where((d) => d.kind == kind && (kind == DocumentKind.parentNationalId || d.ownerId == widget.child.id))
      .firstOrNull;

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    final documents = _documents;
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
              _insuranceCard(),
              _card(DocumentKind.personalImage, Icons.account_circle_rounded, tr('الصورة الشخصية', 'Personal image')),
              _card(DocumentKind.birthCertificate, Icons.description_rounded, tr('شهادة الميلاد', 'Birth certificate')),
              // The parent's ID is not shown to a student
              if (!(AuthService.instance.session?.isStudent ?? false))
                _card(DocumentKind.parentNationalId, Icons.badge_rounded, tr('بطاقة هوية ولي الأمر', 'Parent national ID')),
            ],
          ],
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(tr('المستندات', 'Documents'), style: const TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
            Text(widget.child.name, style: const TextStyle(fontSize: 12, color: Colors.white70)),
          ],
        ),
      ),
      body: body,
    );
  }

  Widget _insuranceCard() {
    final palette = context.palette;
    final insurance = _insurance;
    final String? note;
    if (_insuranceFailed) {
      note = tr('تعذر تحميل بيانات التأمين الصحي', 'Could not load the health insurance data');
    } else if (_insuranceLoaded && insurance == null) {
      note = tr('لم تضفه المدرسة بعد', 'Not added by the school yet');
    } else {
      note = null;
    }

    return Card(
      key: const ValueKey('document-health-insurance'),
      elevation: 0,
      color: palette.card,
      margin: const EdgeInsets.only(bottom: 14),
      clipBehavior: Clip.antiAlias,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18), side: BorderSide(color: palette.line)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ListTile(
            leading: const Icon(Icons.health_and_safety_rounded, color: AppTheme.blue),
            title: Text(tr('التأمين الصحي', 'Health insurance'),
                style: TextStyle(fontWeight: FontWeight.bold, color: palette.ink)),
            subtitle: note == null ? null : Text(note, style: TextStyle(color: palette.muted)),
            trailing: _insuranceFailed
                ? IconButton(
                    key: const ValueKey('insurance-retry'),
                    tooltip: tr('إعادة المحاولة', 'Try again'),
                    icon: const Icon(Icons.refresh_rounded),
                    onPressed: _loadInsurance,
                  )
                : null,
          ),
          if (insurance != null)
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 0, 12, 14),
              child: ListenableBuilder(
                listenable: ChildPhotos.instance,
                builder: (context, _) => HealthInsuranceCard(
                  insurance: insurance,
                  studentName: widget.child.name,
                  gradeName: widget.child.gradeName,
                  sectionName: widget.child.sectionName,
                  // Not a picture the school has removed
                  photo: _find(DocumentKind.personalImage) == null ? null : ChildPhotos.instance.of(widget.child.id),
                  logo: _logo,
                ),
              ),
            )
          else if (!_insuranceLoaded && !_insuranceFailed)
            const Padding(
              padding: EdgeInsets.only(bottom: 16),
              child: Center(child: CircularProgressIndicator()),
            ),
        ],
      ),
    );
  }

  Widget _card(DocumentKind kind, IconData icon, String title) {
    final palette = context.palette;
    final document = _find(kind);
    return Card(
      key: ValueKey('document-${kind.name}'),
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

  final FamilyDocument document;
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

  final FamilyDocument document;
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
