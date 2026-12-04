import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:smart_school_teacher/features/school/school_info_screen.dart';
import 'package:smart_school_teacher/features/school/school_info_service.dart';

// Made-up data only
void _phoneSize(WidgetTester tester) {
  tester.view.physicalSize = const Size(1080, 2400);
  tester.view.devicePixelRatio = 2.6;
  addTearDown(tester.view.reset);
}

Future<void> _open(WidgetTester tester, SchoolInfo? info) async {
  _phoneSize(tester);
  await tester.pumpWidget(MaterialApp(
    home: Directionality(
      textDirection: TextDirection.rtl,
      child: SchoolInfoScreen(key: UniqueKey(), showMapTiles: false, loadSchoolInfo: () async => info),
    ),
  ));
  await tester.pumpAndSettle();
}

const _full = SchoolInfo(
  nameAr: 'مدرسة تجريبية',
  nameEn: 'Test School',
  governorate: 'محافظة تجريبية',
  city: 'مدينة تجريبية',
  principalName: 'أحمد محمود',
  phone: '0100 000 0000',
  email: 'info@example.com',
  address: 'عنوان تجريبي',
  latitude: 30.0444,
  longitude: 31.2357,
  album: [
    AlbumImage(id: 'a1', url: 'http://localhost/upload/school-album/1.jpg', fileName: '1.jpg'),
    AlbumImage(id: 'a2', url: 'http://localhost/upload/school-album/2.jpg', fileName: '2.jpg'),
    AlbumImage(id: 'v1', url: 'http://localhost/upload/school-album/v.mp4', fileName: 'v.mp4', contentType: 'video/mp4'),
  ],
);

void main() {
  testWidgets('header: logo, both names and the city / governorate', (tester) async {
    await _open(tester, _full);
    expect(find.byKey(const ValueKey('school-logo')), findsOneWidget);
    expect(find.text('مدرسة تجريبية'), findsWidgets);
    expect(find.text('Test School'), findsOneWidget);
    expect(find.descendant(of: find.byKey(const ValueKey('school-place')), matching: find.text('مدينة تجريبية · محافظة تجريبية')),
        findsOneWidget);
  });

  testWidgets('quick actions only for what the school has', (tester) async {
    await _open(tester, _full);
    for (final key in ['action-call', 'action-email', 'action-directions', 'action-copy-address']) {
      expect(find.byKey(ValueKey(key)), findsOneWidget, reason: key);
    }
    await _open(tester, const SchoolInfo(nameAr: 'مدرسة', nameEn: 'School', phone: '0123'));
    expect(find.byKey(const ValueKey('action-call')), findsOneWidget);
    expect(find.byKey(const ValueKey('action-email')), findsNothing);
    expect(find.byKey(const ValueKey('action-directions')), findsNothing);
    expect(find.byKey(const ValueKey('action-copy-address')), findsNothing);
  });

  testWidgets('principal, details and contacts', (tester) async {
    await _open(tester, _full);
    expect(find.descendant(of: find.byKey(const ValueKey('school-principal')), matching: find.text('أحمد محمود')), findsOneWidget);
    expect(find.descendant(of: find.byKey(const ValueKey('school-principal')), matching: find.text('أ م')), findsOneWidget);
    expect(find.descendant(of: find.byKey(const ValueKey('school-details')), matching: find.text('مدينة تجريبية')), findsOneWidget);
    expect(find.text('0100 000 0000'), findsOneWidget);
    expect(find.text('info@example.com'), findsOneWidget);
    expect(find.text('عنوان تجريبي'), findsOneWidget);

    // Copy the address from the quick actions (the test answers the clipboard call)
    tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(SystemChannels.platform, (_) async => null);
    await tester.tap(find.byKey(const ValueKey('action-copy-address')));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 500));
    expect(find.text('تم نسخ العنوان'), findsOneWidget);
  });

  testWidgets('location and album, "see all" opens the grid and the viewer', (tester) async {
    await _open(tester, _full);
    await tester.scrollUntilVisible(find.byKey(const ValueKey('album-all')), 300, scrollable: find.byType(Scrollable).first);
    expect(find.text('موقع المدرسة'), findsOneWidget);
    expect(find.text('ألبوم المدرسة'), findsOneWidget);
    expect(find.byKey(const ValueKey('album-slide-0')), findsOneWidget);

    await tester.tap(find.byKey(const ValueKey('album-all')));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('album-grid-0')), findsOneWidget);
    expect(find.byKey(const ValueKey('album-grid-2')), findsOneWidget);
    expect(find.byKey(const ValueKey('album-video-play')), findsOneWidget);

    await tester.tap(find.byKey(const ValueKey('album-grid-1')));
    await tester.pumpAndSettle();
    expect(find.text('2 / 3'), findsOneWidget);
  });

  testWidgets('a school with only its name: no empty sections', (tester) async {
    await _open(tester, const SchoolInfo(nameAr: 'مدرسة', nameEn: ''));
    expect(find.byKey(const ValueKey('school-principal')), findsNothing);
    expect(find.byKey(const ValueKey('school-details')), findsNothing);
    expect(find.text('بيانات التواصل'), findsNothing);
    expect(find.text('موقع المدرسة'), findsNothing);
    expect(find.byKey(const ValueKey('school-place')), findsNothing);
    expect(find.text('لا توجد صور أو فيديوهات في الألبوم بعد.'), findsOneWidget);
  });

  testWidgets('collapses to a bar with the name when scrolled', (tester) async {
    await _open(tester, _full);
    await tester.drag(find.byType(Scrollable).first, const Offset(0, -500));
    await tester.pumpAndSettle();
    final title = tester.widget<AnimatedOpacity>(
        find.ancestor(of: find.text('مدرسة تجريبية'), matching: find.byType(AnimatedOpacity)).first);
    expect(title.opacity, 1);
  });

  testWidgets('not set up yet / failed', (tester) async {
    await _open(tester, null);
    expect(find.text('لم تُضف بيانات المدرسة بعد.'), findsOneWidget);
  });
}
