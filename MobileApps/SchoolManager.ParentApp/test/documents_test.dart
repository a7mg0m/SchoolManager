import 'dart:convert';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:smart_school_parent/core/theme/app_theme.dart';
import 'package:smart_school_parent/features/children/children_service.dart';
import 'package:smart_school_parent/features/documents/documents_screen.dart';
import 'package:smart_school_parent/features/documents/documents_service.dart';
import 'package:smart_school_parent/features/documents/health_insurance.dart';
import 'package:smart_school_parent/features/documents/health_insurance_card.dart';

/// A 1x1 PNG
final _png = base64Decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==');

const _child = Child(
  id: 'child-1', fullNameAr: 'طالب تجريبي', fullNameEn: 'Test Student', gender: 'Male',
  stageName: '', gradeName: '', sectionName: '',
);

class _FakeService extends DocumentsService {
  _FakeService(this.insurance);
  final HealthInsurance? Function() insurance;
  final asked = <String>[];

  @override
  Future<List<FamilyDocument>> getMine() async => [];

  @override
  Future<HealthInsurance?> getHealthInsurance(String childId) async {
    asked.add(childId);
    return insurance();
  }
}

HealthInsurance _full([String text = 'قيمة']) => HealthInsurance.fromJson({
      'insuranceNumber': '0012-034/05-0006789',
      'years': ['2025 - 2026', '2026 - 2027'],
      'schoolNameAr': text, 'schoolNameEn': text, 'schoolAddress': text,
      'governorate': text, 'city': text, 'principalName': text,
      'cardDetails': {'specialistClinic': text, 'hospital': text, 'insuranceBranchManager': text},
    });

Widget _screen(DocumentsService service) => MaterialApp(
      theme: AppTheme.light,
      home: Directionality(
        textDirection: TextDirection.rtl,
        child: DocumentsScreen(child: _child, service: service, loadSchoolInfo: () async => null),
      ),
    );

void main() {
  testWidgets('The card of the opened child: the number as saved, left to right, and the years', (tester) async {
    final service = _FakeService(_full);
    tester.view.physicalSize = const Size(1200, 4000);
    addTearDown(tester.view.resetPhysicalSize);
    await tester.pumpWidget(_screen(service));
    await tester.pumpAndSettle();

    expect(service.asked, ['child-1']);
    expect(find.byKey(const ValueKey('insurance-front')), findsOneWidget);
    expect(find.byKey(const ValueKey('insurance-back')), findsOneWidget);
    final number = tester.widget<SelectableText>(find.byKey(const ValueKey('insurance-number')));
    expect(number.data, '0012-034/05-0006789');
    expect(number.textDirection, TextDirection.ltr);
    expect(tester.widget<Text>(find.text('2025 - 2026')).textDirection, TextDirection.ltr);
    expect(find.byKey(const ValueKey('document-birthCertificate')), findsOneWidget);
  });

  test('Governorate, city and principal come with the school; the rest with the card details', () {
    final i = HealthInsurance.fromJson({
      'governorate': ' G ', 'city': 'C', 'principalName': 'P', 'cardDetails': {'hospital': 'H', 'governorate': 'old'},
    });
    expect([i.governorate, i.city, i.principalName, i.hospital], ['G', 'C', 'P', 'H']);
  });

  testWidgets('No insurance data: no card, the documents are shown', (tester) async {
    tester.view.physicalSize = const Size(1200, 4000);
    addTearDown(tester.view.resetPhysicalSize);
    await tester.pumpWidget(_screen(_FakeService(() => null)));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('document-health-insurance')), findsOneWidget);
    expect(find.byType(HealthInsuranceCard), findsNothing);
    expect(find.byKey(const ValueKey('insurance-retry')), findsNothing);
    expect(find.byKey(const ValueKey('document-personalImage')), findsOneWidget);
  });

  testWidgets('Insurance could not be loaded: the documents are shown and it can be tried again', (tester) async {
    var fail = true;
    tester.view.physicalSize = const Size(1200, 4000);
    addTearDown(tester.view.resetPhysicalSize);
    await tester.pumpWidget(_screen(_FakeService(() => fail ? throw const DocumentsException('x') : _full())));
    await tester.pumpAndSettle();
    expect(find.byType(HealthInsuranceCard), findsNothing);
    expect(find.byKey(const ValueKey('document-personalImage')), findsOneWidget);

    fail = false;
    await tester.tap(find.byKey(const ValueKey('insurance-retry')));
    await tester.pumpAndSettle();
    expect(find.byType(HealthInsuranceCard), findsOneWidget);
    expect(find.byKey(const ValueKey('insurance-retry')), findsNothing);
  });

  for (final (name, width, scale, insurance) in [
    ('missing values', 360.0, 1.0, const HealthInsurance(number: '1')),
    ('long values on a narrow phone with large text', 300.0, 1.6, _full('نص طويل جداً للتجربة ' * 10)),
  ]) {
    testWidgets('The card fits: $name', (tester) async {
      tester.view.physicalSize = const Size(1200, 12000);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(MaterialApp(
        home: Directionality(
          textDirection: TextDirection.rtl,
          child: MediaQuery(
            data: MediaQueryData(textScaler: TextScaler.linear(scale)),
            child: Scaffold(
              body: SingleChildScrollView(
                child: Align(
                  child: SizedBox(
                    width: width,
                    child: HealthInsuranceCard(insurance: insurance, studentName: 'طالب تجريبي', photo: _png, logo: _png),
                  ),
                ),
              ),
            ),
          ),
        ),
      ));
      await tester.pump();

      // A RenderFlex overflow would be reported here
      expect(tester.takeException(), isNull);
      expect(tester.getSize(find.byKey(const ValueKey('insurance-back'))).height, greaterThanOrEqualTo(width * .63));
    });
  }

  testWidgets('A damaged logo is left out', (tester) async {
    await tester.runAsync(() async {
      await tester.pumpWidget(MaterialApp(
        home: Scaffold(
          body: SingleChildScrollView(
            child: HealthInsuranceCard(
              insurance: const HealthInsurance(number: '1'),
              studentName: 'x',
              logo: Uint8List.fromList(utf8.encode('not a picture')),
            ),
          ),
        ),
      ));
      await Future<void>.delayed(const Duration(milliseconds: 300));
    });
    await tester.pump();
    expect(find.byKey(const ValueKey('insurance-logo')), findsNothing);
    expect(find.byKey(const ValueKey('insurance-front')), findsOneWidget);
  });

  testWidgets('Front is a school ID with the address as footer; the back is the insurance', (tester) async {
    const longPrincipal = 'مدير تجريبي باسم طويل جداً جداً جداً جداً جداً جداً جداً جداً';
    await tester.pumpWidget(const MaterialApp(
      home: Scaffold(
        body: SingleChildScrollView(
          child: SizedBox(
            width: 360,
            child: HealthInsuranceCard(
              insurance: HealthInsurance(
                number: '1',
                years: ['2025 - 2026'],
                schoolNameAr: 'مدرسة تجريبية',
                schoolNameEn: 'Test school',
                schoolAddress: 'عنوان تجريبي',
                principalName: longPrincipal,
                hospital: 'مستشفى تجريبي',
                academicYearName: '2025 - 2026',
              ),
              studentName: 'طالب تجريبي',
              gradeName: 'الصف الأول',
              sectionName: 'فصل أ',
            ),
          ),
        ),
      ),
    ));
    final front = find.byKey(const ValueKey('insurance-front'));
    final back = find.byKey(const ValueKey('insurance-back'));
    Finder inFront(String text) => find.descendant(of: front, matching: find.text(text));
    Finder inBack(String text) => find.descendant(of: back, matching: find.text(text));
    for (final text in ['طالب تجريبي', 'الصف الأول', 'فصل أ', longPrincipal]) {
      expect(inFront(text), findsOneWidget, reason: text);
    }
    expect(find.descendant(of: front, matching: find.byKey(const ValueKey('insurance-school'))), findsOneWidget);
    expect(find.descendant(of: find.byKey(const ValueKey('insurance-address')), matching: find.text('عنوان تجريبي')), findsOneWidget);
    expect(inBack('عنوان تجريبي'), findsNothing);
    expect(inBack('مستشفى تجريبي'), findsOneWidget);
    expect(inBack('2025 - 2026'), findsOneWidget);
    // The long principal's name: one line, made smaller, nothing overflows
    final principal = find.byKey(const ValueKey('insurance-principal'));
    expect(tester.getSize(principal).height, lessThan(24));
    expect(tester.takeException(), isNull);
    expect(tester.getSize(front).height, greaterThanOrEqualTo(360 * .63));
  });
}
