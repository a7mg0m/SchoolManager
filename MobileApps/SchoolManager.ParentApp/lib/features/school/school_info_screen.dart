import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:video_player/video_player.dart';

import '../../core/theme/app_theme.dart';
import 'school_info_service.dart';
import 'school_location_map.dart';
import '../../core/i18n/app_language.dart';

/// About the school: a header with the logo over a drawn campus, quick actions (call, email, directions),
/// the principal, the school's details and contacts, its location and the album.
class SchoolInfoScreen extends StatefulWidget {
  const SchoolInfoScreen({super.key, this.loadSchoolInfo, this.showMapTiles = true});

  /// Defaults to the API (tests pass their own)
  final Future<SchoolInfo?> Function()? loadSchoolInfo;

  /// False in widget tests (no network for the map images)
  final bool showMapTiles;

  @override
  State<SchoolInfoScreen> createState() => _SchoolInfoScreenState();
}

class _SchoolInfoScreenState extends State<SchoolInfoScreen> {
  Color get _muted => context.palette.muted;
  static const _red = Color(0xFFD93025);
  static const _deep = Color(0xFF06468F);

  SchoolInfo? _info;
  String? _error;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _loading = _info == null;
      _error = null;
    });
    try {
      final loader = widget.loadSchoolInfo ?? SchoolInfoService.instance.getSchoolInfo;
      final result = await loader();
      if (!mounted) return;
      setState(() {
        _info = result;
        _loading = false;
      });
    } on SchoolInfoException catch (e) {
      if (!mounted) return;
      setState(() {
        _error = e.message;
        _loading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final info = _info;
    if (_loading || _error != null || info == null) {
      return Scaffold(
        appBar: AppBar(title: Text(tr('عن المدرسة', 'About the school'), style: const TextStyle(fontWeight: FontWeight.bold))),
        body: SafeArea(
          child: _loading
              ? const Center(child: CircularProgressIndicator())
              : _error != null
                  ? _centerMessage(Icons.error_outline_rounded, _error!, retry: true)
                  : _centerMessage(Icons.school_outlined, tr('لم تُضف بيانات المدرسة بعد.', 'The school has not added its information yet.')),
        ),
      );
    }
    return Scaffold(
      body: RefreshIndicator(
        onRefresh: _load,
        edgeOffset: 120,
        child: CustomScrollView(
          physics: const AlwaysScrollableScrollPhysics(parent: BouncingScrollPhysics()),
          slivers: [
            _header(info),
            SliverPadding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 28),
              sliver: SliverList(delegate: SliverChildListDelegate(_sections(info))),
            ),
          ],
        ),
      ),
    );
  }

  // ----- Header -----

  /// Collapsing header: the campus drawing, the logo in a glowing ring, the name and the city.
  /// Scrolled up, it becomes a bar with the school name.
  Widget _header(SchoolInfo info) {
    final topInset = MediaQuery.of(context).padding.top;
    final place = [info.city, info.governorate].whereType<String>().join(' · ');
    return SliverAppBar(
      pinned: true,
      stretch: true,
      expandedHeight: 330,
      backgroundColor: _deep,
      foregroundColor: Colors.white,
      surfaceTintColor: Colors.transparent,
      systemOverlayStyle: SystemUiOverlayStyle.light,
      flexibleSpace: LayoutBuilder(
        builder: (context, constraints) {
          final collapsed = constraints.maxHeight <= kToolbarHeight + topInset + 20;
          return FlexibleSpaceBar(
            stretchModes: const [StretchMode.zoomBackground],
            titlePadding: const EdgeInsetsDirectional.only(start: 56, end: 16, bottom: 16),
            title: AnimatedOpacity(
              opacity: collapsed ? 1 : 0,
              duration: const Duration(milliseconds: 200),
              child: Text(info.name, maxLines: 1, overflow: TextOverflow.ellipsis,
                  style: const TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: Colors.white)),
            ),
            background: Stack(
              fit: StackFit.expand,
              children: [
                const DecoratedBox(
                  decoration: BoxDecoration(
                    gradient: LinearGradient(
                      colors: [Color(0xFF2B8CF0), Color(0xFF1265C8), _deep],
                      begin: Alignment.topRight,
                      end: Alignment.bottomLeft,
                    ),
                  ),
                ),
                const CustomPaint(painter: _CampusPainter()),
                Padding(
                  padding: EdgeInsets.only(top: topInset + 30, left: 20, right: 20, bottom: 34),
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      _logo(info),
                      const SizedBox(height: 14),
                      Text(info.name,
                          textAlign: TextAlign.center,
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(color: Colors.white, fontSize: 22, fontWeight: FontWeight.w800, height: 1.25,
                              shadows: [Shadow(color: Color(0x40000000), blurRadius: 12, offset: Offset(0, 2))])),
                      // The name in the other language under it
                      if (info.otherName.isNotEmpty) ...[
                        const SizedBox(height: 3),
                        Text(info.otherName,
                            textAlign: TextAlign.center,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(color: Colors.white70, fontSize: 14, letterSpacing: .3)),
                      ],
                      if (place.isNotEmpty) ...[
                        const SizedBox(height: 10),
                        Container(
                          key: const ValueKey('school-place'),
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 5),
                          decoration: BoxDecoration(
                            color: Colors.white.withValues(alpha: .16),
                            borderRadius: BorderRadius.circular(20),
                            border: Border.all(color: Colors.white.withValues(alpha: .28)),
                          ),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              const Icon(Icons.place_rounded, color: Colors.white, size: 15),
                              const SizedBox(width: 4),
                              Flexible(
                                child: Text(place, maxLines: 1, overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(color: Colors.white, fontSize: 12.5, fontWeight: FontWeight.w600)),
                              ),
                            ],
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
                // The page's rounded top edge
                Positioned(
                  left: 0,
                  right: 0,
                  bottom: -1,
                  child: Container(
                    height: 24,
                    decoration: BoxDecoration(
                      color: Theme.of(context).scaffoldBackgroundColor,
                      borderRadius: const BorderRadius.vertical(top: Radius.circular(28)),
                    ),
                  ),
                ),
              ],
            ),
          );
        },
      ),
    );
  }

  /// Logo in a white disc with a soft glowing ring
  Widget _logo(SchoolInfo info) {
    return Container(
      key: const ValueKey('school-logo'),
      width: 112,
      height: 112,
      padding: const EdgeInsets.all(5),
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        gradient: const SweepGradient(colors: [Colors.white, Color(0xFF9AD0FF), Colors.white, Color(0xFFFFE08A), Colors.white]),
        boxShadow: [
          BoxShadow(color: Colors.white.withValues(alpha: .35), blurRadius: 28, spreadRadius: 2),
          const BoxShadow(color: Color(0x40000000), blurRadius: 18, offset: Offset(0, 8)),
        ],
      ),
      child: Container(
        padding: const EdgeInsets.all(11),
        decoration: const BoxDecoration(color: Colors.white, shape: BoxShape.circle),
        child: ClipOval(
          child: info.logo != null
              ? Image.memory(info.logo!, fit: BoxFit.contain, errorBuilder: (_, __, ___) => _defaultLogo())
              : _defaultLogo(),
        ),
      ),
    );
  }

  Widget _defaultLogo() => Image.asset('assets/images/logo.png', fit: BoxFit.contain);

  // ----- Sections -----

  List<Widget> _sections(SchoolInfo info) {
    final details = [
      if (info.governorate != null) (Icons.map_rounded, tr('المحافظة', 'Governorate'), info.governorate!, const Color(0xFF8957E5)),
      if (info.city != null) (Icons.location_city_rounded, tr('المدينة', 'City'), info.city!, const Color(0xFF0FA5A5)),
    ];
    final contacts = [
      if (info.phone != null) (Icons.phone_rounded, tr('الهاتف', 'Phone'), info.phone!, const Color(0xFF13A86B)),
      if (info.email != null) (Icons.alternate_email_rounded, tr('البريد الإلكتروني', 'Email'), info.email!, const Color(0xFFE0457B)),
      if (info.address != null) (Icons.location_on_rounded, tr('العنوان', 'Address'), info.address!, const Color(0xFFF08C00)),
    ];
    final actions = _actions(info);
    var order = 0;
    Widget reveal(Widget child) => _Reveal(order: order++, child: child);

    return [
      if (actions.isNotEmpty) reveal(_actionsRow(actions)),
      if (info.principalName != null) ...[
        const SizedBox(height: 18),
        reveal(_principal(info.principalName!)),
      ],
      if (details.isNotEmpty) ...[
        const SizedBox(height: 22),
        reveal(_sectionTitle(tr('بيانات المدرسة', 'School details'), Icons.info_rounded)),
        reveal(Row(
          key: const ValueKey('school-details'),
          children: [
            for (var i = 0; i < details.length; i++) ...[
              if (i > 0) const SizedBox(width: 12),
              Expanded(child: _detailTile(details[i].$1, details[i].$2, details[i].$3, details[i].$4)),
            ],
          ],
        )),
      ],
      if (contacts.isNotEmpty) ...[
        const SizedBox(height: 22),
        reveal(_sectionTitle(tr('بيانات التواصل', 'Contact details'), Icons.contact_phone_rounded)),
        reveal(Container(
          decoration: BoxDecoration(
            color: context.palette.card,
            borderRadius: BorderRadius.circular(22),
            border: Border.all(color: context.palette.line),
          ),
          child: Column(
            children: [
              for (var i = 0; i < contacts.length; i++) ...[
                if (i > 0) Divider(height: 1, indent: 66, color: context.palette.divider),
                _contactRow(contacts[i].$1, contacts[i].$2, contacts[i].$3, contacts[i].$4),
              ],
            ],
          ),
        )),
      ],
      if (info.hasLocation) ...[
        const SizedBox(height: 22),
        reveal(_sectionTitle(tr('موقع المدرسة', 'School location'), Icons.map_rounded)),
        reveal(SchoolLocationCard(
          latitude: info.latitude!,
          longitude: info.longitude!,
          schoolName: info.name,
          address: info.address,
          showTiles: widget.showMapTiles,
        )),
      ],
      const SizedBox(height: 22),
      reveal(_sectionTitle(
        tr('ألبوم المدرسة', 'School album'),
        Icons.photo_library_rounded,
        count: info.album.length,
        trailing: info.album.length > 1
            ? TextButton.icon(
                key: const ValueKey('album-all'),
                style: TextButton.styleFrom(visualDensity: VisualDensity.compact),
                onPressed: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => AlbumGridScreen(images: info.album))),
                icon: const Icon(Icons.grid_view_rounded, size: 18),
                label: Text(tr('عرض الكل', 'See all')),
              )
            : null,
      )),
      if (info.album.isEmpty)
        reveal(Container(
          padding: const EdgeInsets.symmetric(vertical: 30),
          decoration: BoxDecoration(
            color: context.palette.card,
            borderRadius: BorderRadius.circular(22),
            border: Border.all(color: context.palette.line),
          ),
          child: Column(
            children: [
              Icon(Icons.photo_outlined, size: 46, color: context.palette.faint),
              const SizedBox(height: 8),
              Text(tr('لا توجد صور أو فيديوهات في الألبوم بعد.', 'No photos or videos in the album yet.'), style: TextStyle(color: _muted)),
            ],
          ),
        ))
      else
        reveal(AlbumSlider(
          images: info.album,
          onOpen: (i) => Navigator.of(context).push(MaterialPageRoute(
            builder: (_) => AlbumViewerScreen(images: info.album, initialIndex: i),
          )),
        )),
    ];
  }

  /// Call, email, directions, share the address: only those the school has data for
  List<(IconData, String, Color, String, VoidCallback)> _actions(SchoolInfo info) => [
        if (info.phone != null)
          (Icons.call_rounded, tr('اتصال', 'Call'), const Color(0xFF13A86B), 'action-call',
              () => _launch(Uri(scheme: 'tel', path: info.phone!.replaceAll(RegExp(r'[^\d+]'), '')), tr('تعذر فتح الاتصال.', 'Could not start the call.'))),
        if (info.email != null)
          (Icons.mail_rounded, tr('مراسلة', 'Email'), const Color(0xFFE0457B), 'action-email',
              () => _launch(Uri(scheme: 'mailto', path: info.email!), tr('تعذر فتح البريد.', 'Could not open the email app.'))),
        if (info.hasLocation)
          (Icons.directions_rounded, tr('الاتجاهات', 'Directions'), AppTheme.blue, 'action-directions',
              () => MapLinks.open(context, MapLinks.directions(info.latitude!, info.longitude!))),
        if (info.address != null)
          (Icons.content_copy_rounded, tr('نسخ العنوان', 'Copy address'), const Color(0xFFF08C00), 'action-copy-address',
              () => _copy(info.address!, tr('العنوان', 'Address'))),
      ];

  Widget _actionsRow(List<(IconData, String, Color, String, VoidCallback)> actions) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 14, horizontal: 6),
      decoration: BoxDecoration(
        color: context.palette.card,
        borderRadius: BorderRadius.circular(24),
        border: Border.all(color: context.palette.line),
        boxShadow: const [BoxShadow(color: Color(0x14000000), blurRadius: 24, offset: Offset(0, 10))],
      ),
      child: Row(
        children: [
          for (final a in actions)
            Expanded(
              child: InkWell(
                key: ValueKey(a.$4),
                borderRadius: BorderRadius.circular(16),
                onTap: a.$5,
                child: Padding(
                  padding: const EdgeInsets.symmetric(vertical: 4),
                  child: Column(
                    children: [
                      Container(
                        width: 50,
                        height: 50,
                        decoration: BoxDecoration(
                          shape: BoxShape.circle,
                          gradient: LinearGradient(
                            colors: [a.$3.withValues(alpha: .85), a.$3],
                            begin: Alignment.topLeft,
                            end: Alignment.bottomRight,
                          ),
                          boxShadow: [BoxShadow(color: a.$3.withValues(alpha: .35), blurRadius: 12, offset: const Offset(0, 5))],
                        ),
                        child: Icon(a.$1, color: Colors.white, size: 24),
                      ),
                      const SizedBox(height: 7),
                      Text(a.$2,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: context.palette.ink)),
                    ],
                  ),
                ),
              ),
            ),
        ],
      ),
    );
  }

  /// The principal: initials in a ring and the name
  Widget _principal(String name) {
    final initials = name.trim().split(RegExp(r'\s+')).where((w) => w.isNotEmpty).take(2).map((w) => w.characters.first).join(' ');
    return Container(
      key: const ValueKey('school-principal'),
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(22),
        gradient: LinearGradient(
          colors: [const Color(0xFFFFB547).withValues(alpha: .18), const Color(0xFFFF7A59).withValues(alpha: .10)],
          begin: AlignmentDirectional.centerStart,
          end: AlignmentDirectional.centerEnd,
        ),
        border: Border.all(color: const Color(0xFFFFB547).withValues(alpha: .35)),
      ),
      child: Row(
        children: [
          Container(
            width: 54,
            height: 54,
            alignment: Alignment.center,
            decoration: const BoxDecoration(
              shape: BoxShape.circle,
              gradient: LinearGradient(colors: [Color(0xFFFFB547), Color(0xFFFF7A59)], begin: Alignment.topLeft, end: Alignment.bottomRight),
            ),
            child: Text(initials, style: const TextStyle(color: Colors.white, fontSize: 18, fontWeight: FontWeight.bold)),
          ),
          const SizedBox(width: 14),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(tr('مدير المدرسة', 'School principal'), style: TextStyle(fontSize: 12, color: _muted, fontWeight: FontWeight.w600)),
                const SizedBox(height: 2),
                Text(name, style: TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: context.palette.ink)),
              ],
            ),
          ),
          const Icon(Icons.workspace_premium_rounded, color: Color(0xFFFF9F43), size: 30),
        ],
      ),
    );
  }

  /// Governorate / city: a coloured tile
  Widget _detailTile(IconData icon, String label, String value, Color color) {
    return Container(
      clipBehavior: Clip.antiAlias,
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: context.palette.card,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: context.palette.line),
      ),
      child: Stack(
        clipBehavior: Clip.none,
        children: [
          // A large faded copy of the icon in the corner
          PositionedDirectional(
            end: -10,
            bottom: -14,
            child: Icon(icon, size: 64, color: color.withValues(alpha: .08)),
          ),
          Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                width: 38,
                height: 38,
                decoration: BoxDecoration(color: color.withValues(alpha: .14), borderRadius: BorderRadius.circular(12)),
                child: Icon(icon, color: color, size: 21),
              ),
              const SizedBox(height: 10),
              Text(label, style: TextStyle(fontSize: 12, color: _muted)),
              const SizedBox(height: 2),
              Text(value, style: TextStyle(fontSize: 15.5, fontWeight: FontWeight.bold, color: context.palette.ink)),
            ],
          ),
        ],
      ),
    );
  }

  /// One contact detail; tap to copy it
  Widget _contactRow(IconData icon, String label, String value, Color color) {
    return InkWell(
      borderRadius: BorderRadius.circular(22),
      onTap: () => _copy(value, label),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 13),
        child: Row(
          children: [
            Container(
              width: 40,
              height: 40,
              decoration: BoxDecoration(color: color.withValues(alpha: .12), borderRadius: BorderRadius.circular(13)),
              child: Icon(icon, color: color, size: 20),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(label, style: TextStyle(fontSize: 11.5, color: _muted)),
                  const SizedBox(height: 2),
                  Text(value, style: TextStyle(fontSize: 14.5, fontWeight: FontWeight.w600, color: context.palette.ink)),
                ],
              ),
            ),
            Icon(Icons.copy_rounded, size: 18, color: context.palette.faint),
          ],
        ),
      ),
    );
  }

  Future<void> _copy(String value, String label) async {
    await Clipboard.setData(ClipboardData(text: value));
    if (!mounted) return;
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(SnackBar(content: Text(tr('تم نسخ $label', '$label copied'))));
  }

  Future<void> _launch(Uri uri, String failure) async {
    final messenger = ScaffoldMessenger.of(context);
    var opened = false;
    try {
      opened = await launchUrl(uri);
    } catch (_) {
      opened = false;
    }
    if (!opened) {
      messenger
        ..hideCurrentSnackBar()
        ..showSnackBar(SnackBar(content: Text(failure)));
    }
  }

  Widget _sectionTitle(String title, IconData icon, {int? count, Widget? trailing}) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Row(
        children: [
          // An accent bar and the icon
          Container(
            width: 4,
            height: 20,
            decoration: BoxDecoration(
              gradient: const LinearGradient(colors: [Color(0xFF2B8CF0), _deep], begin: Alignment.topCenter, end: Alignment.bottomCenter),
              borderRadius: BorderRadius.circular(4),
            ),
          ),
          const SizedBox(width: 8),
          Icon(icon, size: 20, color: AppTheme.blue),
          const SizedBox(width: 6),
          Expanded(
            child: Row(
              children: [
                Flexible(
                  child: Text(title,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: TextStyle(fontSize: 16.5, fontWeight: FontWeight.bold, color: context.palette.ink)),
                ),
                if (count != null) ...[
                  const SizedBox(width: 6),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 1),
                    decoration: BoxDecoration(color: context.palette.chip, borderRadius: BorderRadius.circular(10)),
                    child: Text('$count', style: TextStyle(fontSize: 12, fontWeight: FontWeight.bold, color: _muted)),
                  ),
                ],
              ],
            ),
          ),
          if (trailing != null) trailing,
        ],
      ),
    );
  }

  Widget _centerMessage(IconData icon, String text, {bool retry = false}) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 56, color: retry ? _red : AppTheme.blue.withValues(alpha: .6)),
            const SizedBox(height: 12),
            Text(text, textAlign: TextAlign.center, style: TextStyle(color: context.palette.ink)),
            if (retry) ...[
              const SizedBox(height: 12),
              FilledButton(onPressed: _load, child: Text(tr('إعادة المحاولة', 'Try again'))),
            ],
          ],
        ),
      ),
    );
  }
}

/// Fades and slides a section in, one after another
class _Reveal extends StatelessWidget {
  const _Reveal({required this.order, required this.child});
  final int order;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    final delay = math.min(order, 8) * 70;
    return TweenAnimationBuilder<double>(
      tween: Tween(begin: 0, end: 1),
      duration: Duration(milliseconds: 380 + delay),
      curve: Interval(delay / (380 + delay), 1, curve: Curves.easeOutCubic),
      builder: (context, t, child) => Opacity(
        opacity: t,
        child: Transform.translate(offset: Offset(0, (1 - t) * 18), child: child),
      ),
      child: child,
    );
  }
}

/// The header's drawing: soft circles, a dot pattern and the outline of a school building with its flag
class _CampusPainter extends CustomPainter {
  const _CampusPainter();

  @override
  void paint(Canvas canvas, Size size) {
    final w = size.width, h = size.height;
    final soft = Paint()..color = Colors.white.withValues(alpha: .07);
    canvas.drawCircle(Offset(w * .92, h * .12), w * .32, soft);
    canvas.drawCircle(Offset(w * .05, h * .55), w * .22, soft);
    canvas.drawCircle(Offset(w * .78, h * .95), w * .18, Paint()..color = Colors.white.withValues(alpha: .05));

    // Dot grid in the top start corner
    final dot = Paint()..color = Colors.white.withValues(alpha: .18);
    for (var r = 0; r < 5; r++) {
      for (var c = 0; c < 6; c++) {
        canvas.drawCircle(Offset(18 + c * 14, h * .16 + r * 14), 1.6, dot);
      }
    }

    // The school: main building with a triangular roof, two wings with windows, a flag on top
    final line = Paint()
      ..color = Colors.white.withValues(alpha: .13)
      ..style = PaintingStyle.fill;
    final base = h - 24;
    final cx = w / 2;
    final bw = math.min(w * .5, 230.0);
    // wings
    canvas.drawRRect(RRect.fromLTRBR(cx - bw * .95, base - 38, cx - bw * .32, base, const Radius.circular(3)), line);
    canvas.drawRRect(RRect.fromLTRBR(cx + bw * .32, base - 38, cx + bw * .95, base, const Radius.circular(3)), line);
    // centre block and roof
    canvas.drawRRect(RRect.fromLTRBR(cx - bw * .34, base - 62, cx + bw * .34, base, const Radius.circular(3)), line);
    canvas.drawPath(
      Path()
        ..moveTo(cx - bw * .42, base - 60)
        ..lineTo(cx, base - 92)
        ..lineTo(cx + bw * .42, base - 60)
        ..close(),
      line,
    );
    // flag
    final pole = Paint()
      ..color = Colors.white.withValues(alpha: .22)
      ..strokeWidth = 2;
    canvas.drawLine(Offset(cx, base - 92), Offset(cx, base - 122), pole);
    canvas.drawPath(
      Path()
        ..moveTo(cx, base - 122)
        ..lineTo(cx + 18, base - 116)
        ..lineTo(cx, base - 110)
        ..close(),
      Paint()..color = Colors.white.withValues(alpha: .25),
    );
    // windows and door (cut-outs drawn darker)
    final window = Paint()..color = const Color(0xFF06468F).withValues(alpha: .35);
    for (final side in [-1, 1]) {
      for (var i = 0; i < 3; i++) {
        final x = cx + side * (bw * .42 + i * bw * .17);
        canvas.drawRRect(RRect.fromLTRBR(x - 6, base - 28, x + 6, base - 16, const Radius.circular(2)), window);
      }
    }
    canvas.drawRRect(RRect.fromLTRBR(cx - 10, base - 26, cx + 10, base, const Radius.circular(8)), window);
    canvas.drawCircle(Offset(cx, base - 44), 7, window);
    // ground
    canvas.drawRect(Rect.fromLTRB(0, base, w, base + 2), Paint()..color = Colors.white.withValues(alpha: .12));
  }

  @override
  bool shouldRepaint(_CampusPainter oldDelegate) => false;
}

/// All the album's photos and videos as a grid; tap one to open the viewer there
class AlbumGridScreen extends StatelessWidget {
  const AlbumGridScreen({super.key, required this.images});

  final List<AlbumImage> images;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(tr('ألبوم المدرسة', 'School album'), style: const TextStyle(fontWeight: FontWeight.bold))),
      body: GridView.builder(
        padding: const EdgeInsets.all(12),
        gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(crossAxisCount: 3, mainAxisSpacing: 8, crossAxisSpacing: 8),
        itemCount: images.length,
        itemBuilder: (context, i) => GestureDetector(
          key: ValueKey('album-grid-$i'),
          onTap: () => Navigator.of(context).push(MaterialPageRoute(
            builder: (_) => AlbumViewerScreen(images: images, initialIndex: i),
          )),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(14),
            child: images[i].isVideo
                ? _videoTile(images[i])
                : _networkImage(images[i].url, BoxFit.cover),
          ),
        ),
      ),
    );
  }
}

/// Network image with a loading and a "broken image" placeholder
Widget _networkImage(String url, BoxFit fit) {
  return Image.network(
    url,
    fit: fit,
    loadingBuilder: (context, child, progress) => progress == null
        ? child
        : ColoredBox(
            color: context.palette.placeholder,
            child: Center(
                child: const SizedBox(
                    width: 22,
                    height: 22,
                    child: CircularProgressIndicator(strokeWidth: 2))),
          ),
    errorBuilder: (context, _, __) => ColoredBox(
      color: context.palette.placeholder,
      child: Center(
          child:
              Icon(Icons.broken_image_outlined, color: context.palette.faint)),
    ),
  );
}

/// Slide of a video: dark tile with a play button and the file name (the video loads only in the viewer)
Widget _videoTile(AlbumImage video) {
  return DecoratedBox(
    decoration: const BoxDecoration(
      gradient: LinearGradient(
        colors: [Color(0xFF1B2A44), Color(0xFF0B1424)],
        begin: Alignment.topCenter,
        end: Alignment.bottomCenter,
      ),
    ),
    child: Stack(
      children: [
        Center(
          child: Container(
            key: const ValueKey('album-video-play'),
            width: 64,
            height: 64,
            decoration: BoxDecoration(
              color: Colors.white.withValues(alpha: .18),
              shape: BoxShape.circle,
              border: Border.all(color: Colors.white70, width: 2),
            ),
            child: const Icon(Icons.play_arrow_rounded,
                color: Colors.white, size: 40),
          ),
        ),
        Positioned(
          left: 12,
          right: 12,
          bottom: 12,
          child: Row(
            children: [
              const Icon(Icons.videocam_rounded,
                  color: Colors.white70, size: 18),
              const SizedBox(width: 6),
              Expanded(
                child: Text(
                  video.fileName.isEmpty
                      ? tr('فيديو', 'Video')
                      : video.fileName,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  textDirection: TextDirection.ltr,
                  style: const TextStyle(
                      color: Colors.white,
                      fontSize: 12.5,
                      fontWeight: FontWeight.w600),
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}

/// Photo slider: large rounded photos with the next one peeking in, dots and a counter.
/// Moves on by itself every [interval]; touching it pauses the auto-play until the swipe ends.
class AlbumSlider extends StatefulWidget {
  const AlbumSlider({
    super.key,
    required this.images,
    required this.onOpen,
    this.interval = const Duration(seconds: 4),
  });

  final List<AlbumImage> images;

  /// Tap on a photo (index in [images])
  final void Function(int index) onOpen;
  final Duration interval;

  @override
  State<AlbumSlider> createState() => _AlbumSliderState();
}

class _AlbumSliderState extends State<AlbumSlider> {
  final _controller = PageController(viewportFraction: .88);
  int _index = 0;
  Timer? _timer;
  bool _userDragging = false;

  @override
  void initState() {
    super.initState();
    _startAutoPlay();
  }

  @override
  void didUpdateWidget(AlbumSlider oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (_index >= widget.images.length) _index = 0;
    _startAutoPlay();
  }

  @override
  void dispose() {
    _timer?.cancel();
    _controller.dispose();
    super.dispose();
  }

  void _startAutoPlay() {
    _timer?.cancel();
    if (widget.images.length < 2) return;
    _timer = Timer.periodic(widget.interval, (_) {
      if (!mounted || _userDragging || !_controller.hasClients) return;
      final next = (_index + 1) % widget.images.length;
      _controller.animateToPage(next,
          duration: const Duration(milliseconds: 550),
          curve: Curves.easeInOutCubic);
    });
  }

  @override
  Widget build(BuildContext context) {
    final images = widget.images;
    return Column(
      children: [
        AspectRatio(
          aspectRatio: 16 / 10,
          child: NotificationListener<ScrollNotification>(
            // Pause the auto-play while the user swipes
            onNotification: (n) {
              if (n is ScrollStartNotification && n.dragDetails != null) {
                _userDragging = true;
              }
              if (n is ScrollEndNotification && _userDragging) {
                _userDragging = false;
                _startAutoPlay();
              }
              return false;
            },
            child: PageView.builder(
              controller: _controller,
              itemCount: images.length,
              onPageChanged: (i) => setState(() => _index = i),
              itemBuilder: (context, i) => AnimatedScale(
                // The current photo is full size, the neighbours slightly smaller
                scale: i == _index ? 1 : .94,
                duration: const Duration(milliseconds: 300),
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 6),
                  child: GestureDetector(
                    key: ValueKey('album-slide-$i'),
                    onTap: () => widget.onOpen(i),
                    child: Hero(
                      tag: 'album-${images[i].id}',
                      child: ClipRRect(
                        borderRadius: BorderRadius.circular(20),
                        child: Stack(
                          fit: StackFit.expand,
                          children: [
                            images[i].isVideo
                                ? _videoTile(images[i])
                                : _networkImage(images[i].url, BoxFit.cover),
                            // Counter on the photo
                            Positioned(
                              top: 10,
                              left: 10,
                              child: Container(
                                padding: const EdgeInsets.symmetric(
                                    horizontal: 9, vertical: 3),
                                decoration: BoxDecoration(
                                    color: Colors.black45,
                                    borderRadius: BorderRadius.circular(20)),
                                child: Text(
                                    tr('${i + 1} من ${images.length}',
                                        '${i + 1} of ${images.length}'),
                                    style: const TextStyle(
                                        color: Colors.white,
                                        fontSize: 11.5,
                                        fontWeight: FontWeight.bold)),
                              ),
                            ),
                            if (!images[i].isVideo)
                              const Positioned(
                                bottom: 10,
                                right: 10,
                                child: Icon(Icons.zoom_out_map_rounded,
                                    color: Colors.white70, size: 20),
                              ),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
        if (images.length > 1) ...[
          const SizedBox(height: 10),
          // Dots (tap one to jump to that photo)
          Wrap(
            alignment: WrapAlignment.center,
            spacing: 6,
            runSpacing: 6,
            children: [
              for (var i = 0; i < images.length; i++)
                GestureDetector(
                  onTap: () => _controller.animateToPage(i,
                      duration: const Duration(milliseconds: 400),
                      curve: Curves.easeOutCubic),
                  child: AnimatedContainer(
                    duration: const Duration(milliseconds: 250),
                    width: i == _index ? 22 : 8,
                    height: 8,
                    decoration: BoxDecoration(
                      color: i == _index ? AppTheme.blue : context.palette.dot,
                      borderRadius: BorderRadius.circular(8),
                    ),
                  ),
                ),
            ],
          ),
        ],
      ],
    );
  }
}

/// Full-screen album: swipe between photos, pinch to zoom
class AlbumViewerScreen extends StatefulWidget {
  const AlbumViewerScreen(
      {super.key, required this.images, this.initialIndex = 0});

  final List<AlbumImage> images;
  final int initialIndex;

  @override
  State<AlbumViewerScreen> createState() => _AlbumViewerScreenState();
}

class _AlbumViewerScreenState extends State<AlbumViewerScreen> {
  late final PageController _controller =
      PageController(initialPage: widget.initialIndex);
  late int _index = widget.initialIndex;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.black,
      appBar: AppBar(
        backgroundColor: Colors.black,
        foregroundColor: Colors.white,
        title: Text('${_index + 1} / ${widget.images.length}',
            style: const TextStyle(fontSize: 16)),
      ),
      body: PageView.builder(
        controller: _controller,
        itemCount: widget.images.length,
        onPageChanged: (i) => setState(() => _index = i),
        itemBuilder: (context, i) => widget.images[i].isVideo
            // Only the page on screen keeps a player (leaving the page disposes it)
            ? AlbumVideoPlayer(
                key: ValueKey('video-${widget.images[i].id}'),
                video: widget.images[i],
                active: i == _index)
            : InteractiveViewer(
                minScale: 1,
                maxScale: 4,
                child: Center(
                  child: Hero(
                    tag: 'album-${widget.images[i].id}',
                    child: _networkImage(widget.images[i].url, BoxFit.contain),
                  ),
                ),
              ),
      ),
    );
  }
}

/// Plays one album video: tap to play / pause, progress bar to seek.
/// Pauses when its page is not the current one ([active] false).
class AlbumVideoPlayer extends StatefulWidget {
  const AlbumVideoPlayer({super.key, required this.video, this.active = true});

  final AlbumImage video;
  final bool active;

  @override
  State<AlbumVideoPlayer> createState() => _AlbumVideoPlayerState();
}

class _AlbumVideoPlayerState extends State<AlbumVideoPlayer> {
  VideoPlayerController? _controller;
  bool _failed = false;

  @override
  void initState() {
    super.initState();
    _init();
  }

  Future<void> _init() async {
    setState(() => _failed = false);
    final controller =
        VideoPlayerController.networkUrl(Uri.parse(widget.video.url));
    _controller = controller;
    controller.addListener(_onTick);
    try {
      await controller.initialize();
      if (!mounted || _controller != controller) return;
      if (widget.active) await controller.play();
      setState(() {});
    } catch (_) {
      if (!mounted || _controller != controller) return;
      setState(() => _failed = true);
    }
  }

  void _onTick() {
    if (mounted) setState(() {});
  }

  @override
  void didUpdateWidget(AlbumVideoPlayer oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.active && !widget.active) _controller?.pause();
  }

  @override
  void dispose() {
    _controller?.removeListener(_onTick);
    _controller?.dispose();
    super.dispose();
  }

  void _toggle() {
    final c = _controller;
    if (c == null || !c.value.isInitialized) return;
    if (c.value.isPlaying) {
      c.pause();
    } else {
      if (c.value.position >= c.value.duration) c.seekTo(Duration.zero);
      c.play();
    }
  }

  static String _time(Duration d) {
    final m = d.inMinutes.remainder(60).toString().padLeft(2, '0');
    final s = d.inSeconds.remainder(60).toString().padLeft(2, '0');
    return d.inHours > 0 ? '${d.inHours}:$m:$s' : '$m:$s';
  }

  @override
  Widget build(BuildContext context) {
    final c = _controller;

    if (_failed) {
      return Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.videocam_off_rounded,
                color: Colors.white54, size: 56),
            const SizedBox(height: 10),
            Text(tr('تعذر تشغيل الفيديو.', 'Could not play the video.'),
                style: TextStyle(color: Colors.white)),
            const SizedBox(height: 10),
            OutlinedButton(
              style: OutlinedButton.styleFrom(
                  foregroundColor: Colors.white,
                  side: const BorderSide(color: Colors.white54)),
              onPressed: () {
                _controller?.removeListener(_onTick);
                _controller?.dispose();
                _controller = null;
                _init();
              },
              child: Text(tr('إعادة المحاولة', 'Try again')),
            ),
          ],
        ),
      );
    }

    if (c == null || !c.value.isInitialized) {
      return const Center(
          child: CircularProgressIndicator(color: Colors.white));
    }

    final value = c.value;
    return Column(
      children: [
        Expanded(
          child: GestureDetector(
            onTap: _toggle,
            child: Stack(
              alignment: Alignment.center,
              children: [
                AspectRatio(
                    aspectRatio: value.aspectRatio, child: VideoPlayer(c)),
                if (!value.isPlaying)
                  Container(
                    width: 72,
                    height: 72,
                    decoration: const BoxDecoration(
                        color: Colors.black54, shape: BoxShape.circle),
                    child: const Icon(Icons.play_arrow_rounded,
                        color: Colors.white, size: 48),
                  ),
                if (value.isBuffering)
                  const CircularProgressIndicator(color: Colors.white),
              ],
            ),
          ),
        ),
        // Controls (left-to-right like every video player)
        Directionality(
          textDirection: TextDirection.ltr,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(4, 4, 12, 12),
            child: Row(
              children: [
                IconButton(
                  color: Colors.white,
                  icon: Icon(value.isPlaying
                      ? Icons.pause_rounded
                      : Icons.play_arrow_rounded),
                  onPressed: _toggle,
                ),
                Expanded(
                  child: VideoProgressIndicator(
                    c,
                    allowScrubbing: true,
                    padding: const EdgeInsets.symmetric(vertical: 10),
                    colors: const VideoProgressColors(
                      playedColor: AppTheme.blue,
                      bufferedColor: Colors.white38,
                      backgroundColor: Colors.white12,
                    ),
                  ),
                ),
                const SizedBox(width: 10),
                Text('${_time(value.position)} / ${_time(value.duration)}',
                    style:
                        const TextStyle(color: Colors.white70, fontSize: 12)),
              ],
            ),
          ),
        ),
      ],
    );
  }
}
