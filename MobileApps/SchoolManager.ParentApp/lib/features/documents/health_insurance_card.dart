import 'dart:typed_data';

import 'package:flutter/material.dart';

import '../../core/i18n/app_language.dart';
import 'health_insurance.dart';

const _deep = Color(0xFF0B4F6C);
const _teal = Color(0xFF0E8F8F);
const _mint = Color(0xFF7FD8BE);
const _sun = Color(0xFFFFC857);
const _coral = Color(0xFFFF6B6B);
const _ink = Color(0xFF12303B);
const _soft = Color(0xFFEAF7F5);

/// Digits and separators read left to right, also in Arabic
TextDirection _directionOf(String text) =>
    RegExp(r'[\u0600-\u06FF]').hasMatch(text) ? TextDirection.rtl : TextDirection.ltr;

/// The child's card, like the one the school prints: the front is a school ID (photo, name, grade, class, academic
/// year, principal, school name and logo, the school's address as a footer) and the back is the health insurance. The
/// colors are the card's own (the same in dark mode). Long values make a side taller. No official logo or protected emblem.
class HealthInsuranceCard extends StatelessWidget {
  const HealthInsuranceCard({
    super.key,
    required this.insurance,
    required this.studentName,
    this.gradeName = '',
    this.sectionName = '',
    this.photo,
    this.logo,
  });

  final HealthInsurance insurance;
  final String studentName;
  final String gradeName;

  /// The class (section)
  final String sectionName;

  /// The child's personal image
  final Uint8List? photo;

  /// The school's logo
  final Uint8List? logo;

  @override
  Widget build(BuildContext context) => Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [_front(), const SizedBox(height: 14), _back()],
      );

  // ---------------- Front: school ID ----------------

  Widget _front() {
    final photo = this.photo;
    final logo = this.logo;
    final school = insurance.schoolName;
    return _side(
      key: const ValueKey('insurance-front'),
      painter: const _FrontPainter(),
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 10, 16, 0),
          child: Row(
            children: [
              Container(
                width: 40,
                height: 40,
                decoration: const BoxDecoration(color: Colors.white, shape: BoxShape.circle),
                child: const Icon(Icons.school_rounded, color: _deep, size: 24),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (school.isNotEmpty)
                      Text(
                        school,
                        key: const ValueKey('insurance-school'),
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                        style: TextStyle(
                          color: Colors.white,
                          fontSize: school.length > 34 ? 12 : 15,
                          fontWeight: FontWeight.bold,
                          height: 1.3,
                        ),
                      ),
                    Text(
                      tr('بطاقة الطالب المدرسية', 'Student ID card'),
                      style: const TextStyle(color: _sun, fontSize: 11, fontWeight: FontWeight.w600, height: 1.3),
                    ),
                  ],
                ),
              ),
              if (logo != null) ...[
                const SizedBox(width: 8),
                // A logo that can't be shown leaves nothing behind
                Image.memory(
                  logo,
                  height: 36,
                  fit: BoxFit.contain,
                  gaplessPlayback: true,
                  frameBuilder: (_, image, __, ___) => Container(
                    key: const ValueKey('insurance-logo'),
                    constraints: const BoxConstraints(maxWidth: 84),
                    padding: const EdgeInsets.all(4),
                    decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(10)),
                    child: image,
                  ),
                  errorBuilder: (_, __, ___) => const SizedBox.shrink(),
                ),
              ],
            ],
          ),
        ),
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 14, 16, 0),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                width: 86,
                height: 108,
                clipBehavior: Clip.antiAlias,
                foregroundDecoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(14),
                  border: Border.all(color: _teal, width: 1.5),
                ),
                decoration: BoxDecoration(
                  color: _soft,
                  borderRadius: BorderRadius.circular(14),
                  border: Border.all(color: Colors.white, width: 4),
                ),
                child: photo == null
                    ? const Icon(Icons.person_rounded, size: 52, color: _mint)
                    : Image.memory(
                        photo,
                        key: const ValueKey('insurance-photo'),
                        fit: BoxFit.cover,
                        // Decoded small: phone pictures are large
                        cacheWidth: 360,
                        gaplessPlayback: true,
                        errorBuilder: (_, __, ___) => const Icon(Icons.person_rounded, size: 52, color: _mint),
                      ),
              ),
              const SizedBox(width: 14),
              Expanded(
                child: Padding(
                  padding: const EdgeInsets.only(top: 24),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      _label(tr('اسم الطالب', 'Student')),
                      Text(studentName, style: const TextStyle(color: _deep, fontSize: 16, fontWeight: FontWeight.bold)),
                      const SizedBox(height: 6),
                      Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Expanded(child: _fact(tr('السنة الدراسية', 'Grade'), gradeName)),
                          const SizedBox(width: 8),
                          Expanded(child: _fact(tr('الفصل', 'Class'), sectionName)),
                          const SizedBox(width: 8),
                          Expanded(child: _fact(tr('العام الأكاديمي', 'Academic year'), insurance.academicYearName)),
                        ],
                      ),
                      const SizedBox(height: 6),
                      _label(tr('مدير المدرسة', 'School principal')),
                      // One line: a long name gets smaller
                      Align(
                        alignment: AlignmentDirectional.centerStart,
                        child: FittedBox(
                          key: const ValueKey('insurance-principal'),
                          fit: BoxFit.scaleDown,
                          alignment: AlignmentDirectional.centerStart,
                          child: Text(
                            insurance.principalName.isEmpty ? '—' : insurance.principalName,
                            maxLines: 1,
                            softWrap: false,
                            style: const TextStyle(color: _deep, fontSize: 12.5, fontWeight: FontWeight.bold, height: 1.35),
                          ),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ],
          ),
        ),
        // The school's address along the bottom
        Container(
          key: const ValueKey('insurance-address'),
          margin: const EdgeInsets.fromLTRB(16, 10, 16, 14),
          padding: const EdgeInsets.only(top: 5),
          decoration: const BoxDecoration(border: Border(top: BorderSide(color: _mint))),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              const Icon(Icons.place_outlined, size: 14, color: _teal),
              const SizedBox(width: 4),
              Flexible(
                child: Text(
                  insurance.schoolAddress.isEmpty ? '—' : insurance.schoolAddress,
                  textAlign: TextAlign.center,
                  style: const TextStyle(color: _deep, fontSize: 11, fontWeight: FontWeight.w600, height: 1.3),
                ),
              ),
            ],
          ),
        ),
      ],
    );
  }

  Widget _fact(String label, String value) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          _label(label),
          Text(
            value.isEmpty ? '—' : value,
            textDirection: value.isEmpty ? null : _directionOf(value),
            style: const TextStyle(color: _deep, fontSize: 12.5, fontWeight: FontWeight.bold, height: 1.35),
          ),
        ],
      );

  // ---------------- Back: health insurance ----------------

  Widget _back() {
    final i = insurance;
    return _side(
      key: const ValueKey('insurance-back'),
      painter: const _BackPainter(),
      children: [
        Container(
          padding: const EdgeInsets.fromLTRB(16, 10, 16, 12),
          decoration: const BoxDecoration(gradient: LinearGradient(colors: [_deep, _teal])),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Container(
                    width: 24,
                    height: 24,
                    decoration: const BoxDecoration(color: Colors.white, shape: BoxShape.circle),
                    child: const Icon(Icons.favorite_rounded, color: _coral, size: 15),
                  ),
                  const SizedBox(width: 6),
                  Flexible(
                    child: Text(
                      tr('كارنيه التأمين الصحي لطلاب المدارس', 'School students health insurance card'),
                      style: const TextStyle(color: Colors.white, fontSize: 13, fontWeight: FontWeight.bold),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 4),
              Text(
                tr('الرقم التأميني', 'Insurance number'),
                textAlign: TextAlign.center,
                style: const TextStyle(color: _sun, fontSize: 12, fontWeight: FontWeight.bold),
              ),
              const SizedBox(height: 5),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 5),
                decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(16)),
                // Exactly as saved, left to right; can be selected and copied
                child: SelectableText(
                  i.number.isEmpty ? '—' : i.number,
                  key: const ValueKey('insurance-number'),
                  textDirection: TextDirection.ltr,
                  textAlign: TextAlign.center,
                  style: const TextStyle(
                    color: _deep,
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                    letterSpacing: 1,
                    fontFeatures: [FontFeature.tabularFigures()],
                  ),
                ),
              ),
            ],
          ),
        ),
        // Covered years: the label and the chips on one line, wrapping when there is no room
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 10, 16, 0),
          child: Wrap(
            key: const ValueKey('insurance-years'),
            spacing: 6,
            runSpacing: 6,
            crossAxisAlignment: WrapCrossAlignment.center,
            children: [
              _label(tr('الأعوام المشمولة', 'Covered years')),
              if (i.years.isEmpty) _value(''),
              for (final year in i.years)
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 2),
                  decoration: BoxDecoration(
                    color: _soft,
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: _teal),
                  ),
                  child: Text(
                    year,
                    textDirection: _directionOf(year),
                    style: const TextStyle(color: _deep, fontSize: 12, fontWeight: FontWeight.bold),
                  ),
                ),
            ],
          ),
        ),
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 12, 16, 22),
          child: Column(
            children: [
              _pair(
                _detail(Icons.place_rounded, _teal, tr('المحافظة', 'Governorate'), i.governorate),
                _detail(Icons.location_city_rounded, _deep, tr('المدينة', 'City'), i.city),
              ),
              _pair(
                _detail(Icons.medical_services_rounded, _coral, tr('العيادة التخصصية', 'Specialist clinic'), i.specialistClinic),
                _detail(Icons.apartment_rounded, _teal, tr('المستشفى', 'Hospital'), i.hospital),
              ),
              _pair(
                _detail(Icons.person_rounded, _deep, tr('مدير فرع التأمين', 'Insurance branch manager'), i.branchManager),
                const SizedBox.shrink(),
              ),
            ],
          ),
        ),
      ],
    );
  }

  Widget _pair(Widget first, Widget second) => Padding(
        padding: const EdgeInsets.only(bottom: 10),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [Expanded(child: first), const SizedBox(width: 10), Expanded(child: second)],
        ),
      );

  Widget _detail(IconData icon, Color color, String label, String value) => Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: 28,
            height: 28,
            decoration: BoxDecoration(color: color, borderRadius: BorderRadius.circular(9)),
            child: Icon(icon, size: 17, color: Colors.white),
          ),
          const SizedBox(width: 8),
          Expanded(
            child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [_label(label), _value(value)]),
          ),
        ],
      );

  Widget _label(String text) =>
      Text(text, style: const TextStyle(color: _teal, fontSize: 10.5, fontWeight: FontWeight.bold, height: 1.3));

  Widget _value(String text) => Text(
        text.isEmpty ? '—' : text,
        style: const TextStyle(color: _ink, fontSize: 12.5, fontWeight: FontWeight.w600, height: 1.35),
      );

  /// One side: at least the shape of the printed card (100 x 63), taller when its text needs it
  Widget _side({required Key key, required CustomPainter painter, required List<Widget> children}) => LayoutBuilder(
        builder: (context, box) => Container(
          key: key,
          constraints: BoxConstraints(minHeight: box.maxWidth * .63),
          clipBehavior: Clip.antiAlias,
          decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(18)),
          foregroundDecoration: BoxDecoration(
            borderRadius: BorderRadius.circular(18),
            border: Border.all(color: _teal),
          ),
          child: CustomPaint(
            painter: painter,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: children,
            ),
          ),
        ),
      );
}

/// A soft heart in the corner and the colored strip at the bottom
void _paintBase(Canvas canvas, Size size) {
  canvas.save();
  canvas.translate(-18, size.height - 112);
  canvas.scale(5.2);
  canvas.drawPath(
    Path()
      ..moveTo(12, 20.5)
      ..cubicTo(12, 20.5, 3, 15, 3, 8.8)
      ..cubicTo(3, 3.5, 9.6, 2.2, 12, 6.5)
      ..cubicTo(14.4, 2.2, 21, 3.5, 21, 8.8)
      ..cubicTo(21, 15, 12, 20.5, 12, 20.5),
    Paint()..color = _soft,
  );
  canvas.restore();

  var left = 0.0;
  for (final (color, part) in const [(_coral, .07), (_sun, .11), (_mint, .17), (_teal, .25), (_deep, .40)]) {
    final width = size.width * part;
    canvas.drawRect(Rect.fromLTWH(left, size.height - 8, width + 1, 8), Paint()..color = color);
    left += width;
  }
}

class _BackPainter extends CustomPainter {
  const _BackPainter();

  @override
  void paint(Canvas canvas, Size size) => _paintBase(canvas, size);

  @override
  bool shouldRepaint(_BackPainter oldDelegate) => false;
}

class _FrontPainter extends CustomPainter {
  const _FrontPainter();

  @override
  void paint(Canvas canvas, Size size) {
    _paintBase(canvas, size);

    final w = size.width;
    for (final (color, y) in const [(_mint, 84.0), (_teal, 77.0), (_deep, 69.0)]) {
      canvas.drawPath(
        Path()
          ..lineTo(w, 0)
          ..lineTo(w, y)
          ..cubicTo(w * .80, y + 18, w * .62, y - 14, w * .42, y)
          ..cubicTo(w * .22, y + 14, w * .10, y + 8, 0, y - 8)
          ..close(),
        Paint()..color = color,
      );
    }
  }

  @override
  bool shouldRepaint(_FrontPainter oldDelegate) => false;
}
