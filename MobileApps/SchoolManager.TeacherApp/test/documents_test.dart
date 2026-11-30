import 'dart:convert';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:smart_school_teacher/core/theme/app_theme.dart';
import 'package:smart_school_teacher/features/documents/documents_screen.dart';
import 'package:smart_school_teacher/features/documents/documents_service.dart';

/// A 1x1 PNG
final _png = base64Decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==');

class _FakeService extends DocumentsService {
  _FakeService(this.load);
  final List<TeacherDocument> Function() load;
  final opened = <String>[];

  @override
  Future<List<TeacherDocument>> getMine() async => load();

  @override
  Future<Uint8List> getFile(TeacherDocument document) async {
    opened.add(document.id);
    return _png;
  }
}

TeacherDocument _doc(Map<String, dynamic> json) => TeacherDocument.fromJson(json)!;

Widget _app(DocumentsService service, {VoidCallback? onSessionExpired}) => MaterialApp(
      theme: AppTheme.light,
      home: DocumentsScreen(service: service, onSessionExpired: onSessionExpired),
    );

void main() {
  test('An unknown document type is skipped', () {
    expect(TeacherDocument.fromJson({'id': 'x', 'type': 9}), isNull);
  });

  testWidgets('Shows the ID and every certificate with its name; pictures are downloaded, a PDF gets a button', (tester) async {
    final service = _FakeService(() => [
          _doc({'id': 'id1', 'type': 1, 'title': null, 'contentType': 'image/png', 'uploadedOn': '2026-01-01'}),
          _doc({'id': 'c1', 'type': 2, 'title': 'Degree', 'contentType': 'application/pdf', 'uploadedOn': '2026-01-01'}),
          _doc({'id': 'c2', 'type': 2, 'title': 'Training', 'contentType': 'application/pdf', 'uploadedOn': '2026-01-01'}),
        ]);
    tester.view.physicalSize = const Size(1200, 3000);
    addTearDown(tester.view.resetPhysicalSize);
    await tester.pumpWidget(_app(service));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('document-national-id')), findsOneWidget);
    expect(find.text('Degree'), findsOneWidget);
    expect(find.text('Training'), findsOneWidget);
    expect(find.byIcon(Icons.picture_as_pdf_rounded), findsNWidgets(2));
    expect(service.opened, ['id1']);
  });

  testWidgets('Nothing uploaded yet: no cards for certificates and no downloads', (tester) async {
    final service = _FakeService(() => []);
    await tester.pumpWidget(_app(service));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('document-national-id')), findsOneWidget);
    expect(find.byIcon(Icons.workspace_premium_rounded), findsNothing);
    expect(service.opened, isEmpty);
  });

  testWidgets('An error can be retried; an ended session signs out', (tester) async {
    var fail = true;
    await tester.pumpWidget(_app(_FakeService(() => fail ? throw const DocumentsException('No connection') : [])));
    await tester.pumpAndSettle();
    expect(find.text('No connection'), findsOneWidget);

    fail = false;
    await tester.tap(find.byType(TextButton));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('document-national-id')), findsOneWidget);

    var signedOut = false;
    await tester.pumpWidget(Container());
    await tester.pumpWidget(_app(
      _FakeService(() => throw const DocumentsException('Ended', sessionExpired: true)),
      onSessionExpired: () => signedOut = true,
    ));
    await tester.pump();
    expect(signedOut, isTrue);
  });
}
