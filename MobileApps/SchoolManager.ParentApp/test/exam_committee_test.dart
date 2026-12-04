import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:smart_school_parent/features/children/children_service.dart';
import 'package:smart_school_parent/features/exams/exams_screen.dart';
import 'package:smart_school_parent/features/exams/exams_service.dart';

// Made-up data only
const _child = Child(
  id: 'c1',
  fullNameAr: 'طالب تجريبي',
  fullNameEn: 'Test student',
  gender: 'Male',
  stageName: 'مرحلة',
  gradeName: 'صف',
  sectionName: 'فصل',
);

void _phoneSize(WidgetTester tester) {
  tester.view.physicalSize = const Size(1080, 2400);
  tester.view.devicePixelRatio = 2.6;
  addTearDown(tester.view.reset);
}

final _now = DateTime(2026, 12, 20, 12);

ChildExam _exam(String id, int type, {num? score, bool pending = false, String? answerModel}) => ChildExam.fromJson({
      'id': id,
      'examType': type,
      'subjectNameAr': 'مادة $id',
      'examDate': '2026-12-0${id.length}',
      'startTime': '09:00:00',
      'endTime': '11:00:00',
      'duration': 120,
      'weight': 100,
      'successScore': 50,
      'score': score,
      'isPassed': score == null ? null : score >= 50,
      'percentage': score,
      'answerModelUrl': answerModel,
      'resultPending': pending,
    });

Future<void> _open(WidgetTester tester, List<ChildExam> exams, Future<ChildCommittee?> Function(String) committee) async {
  _phoneSize(tester);
  await tester.pumpWidget(MaterialApp(
    home: Directionality(
      textDirection: TextDirection.rtl,
      child: ExamsScreen(key: UniqueKey(), child: _child, now: _now, loadExams: (_) async => exams, loadCommittee: committee),
    ),
  ));
  await tester.pumpAndSettle();
}

Future<void> _tab(WidgetTester tester, String label) async {
  final tab = find.descendant(of: find.byType(TabBar), matching: find.text(label));
  await tester.ensureVisible(tab);
  await tester.pumpAndSettle();
  await tester.tap(tab);
  await tester.pumpAndSettle();
}

void main() {
  test('parses the pending flag and the committee', () {
    expect(_exam('a', 4, pending: true).resultPending, true);
    expect(_exam('a', 1).resultPending, false);
    expect(_exam('a', 3).hasCommittee, true);
    expect(_exam('a', 2).hasCommittee, false);
    final c = ChildCommittee.fromJson({'committeeNumber': 7, 'seatNumber': 1203, 'location': 'مكان', 'schoolName': 'مدرسة'})!;
    expect([c.number, c.seatNumber, c.location, c.schoolName], [7, 1203, 'مكان', 'مدرسة']);
    expect(ChildCommittee.fromJson(null), isNull);
  });

  testWidgets('Final tab: committee and seat number; a result not approved yet says so', (tester) async {
    final asked = <String>[];
    await _open(tester, [
      _exam('f', 4, pending: true),
      _exam('qq', 1, score: 40),
    ], (id) async {
      asked.add(id);
      return const ChildCommittee(number: 7, seatNumber: 1203, location: 'مبنى تجريبي', schoolName: 'مدرسة الاختبار');
    });
    expect(asked, ['c1']);

    await _tab(tester, 'نهائي');
    expect(find.byKey(const ValueKey('exam-committee')), findsOneWidget);
    expect(find.descendant(of: find.byKey(const ValueKey('committee-number')), matching: find.text('7')), findsOneWidget);
    expect(find.descendant(of: find.byKey(const ValueKey('seat-number')), matching: find.text('1203')), findsOneWidget);
    expect(find.text('مبنى تجريبي · مدرسة الاختبار'), findsOneWidget);
    expect(find.text('النتيجة لم تُعتمد بعد'), findsOneWidget);
    expect(find.text('بانتظار النتيجة'), findsNothing);

    // Quizzes: no committee card
    await _tab(tester, 'اختبار قصير');
    expect(find.byKey(const ValueKey('exam-committee')), findsNothing);
    expect(find.text('راسب'), findsWidgets);
  });

  testWidgets('no committee / no seat yet / committee failed: the exams still show', (tester) async {
    await _open(tester, [_exam('m', 3)], (_) async => null);
    await _tab(tester, 'منتصف الفصل');
    expect(find.byKey(const ValueKey('exam-committee')), findsNothing);
    expect(find.text('بانتظار النتيجة'), findsOneWidget);

    await _open(tester, [_exam('m', 3)], (_) async => const ChildCommittee(number: 2));
    await _tab(tester, 'منتصف الفصل');
    expect(find.text('لم يُحدد بعد'), findsOneWidget);

    await _open(tester, [_exam('m', 3)], (_) async => throw Exception('down'));
    await _tab(tester, 'منتصف الفصل');
    expect(find.text('مادة m'), findsOneWidget);
    expect(find.byKey(const ValueKey('exam-committee')), findsNothing);
  });

  testWidgets('an upcoming Midterm card shows the committee and seat number', (tester) async {
    await _open(tester, [
      ChildExam.fromJson({
        'id': 'up', 'examType': 3, 'subjectNameAr': 'مادة قادمة', 'examDate': '2026-12-30',
        'startTime': '09:00:00', 'endTime': '11:00:00', 'weight': 100, 'successScore': 50,
      }),
    ], (_) async => const ChildCommittee(number: 4, seatNumber: 1207));
    await _tab(tester, 'منتصف الفصل');
    expect(find.descendant(of: find.byKey(const ValueKey('exam-seat')), matching: find.text('لجنة 4 · رقم الجلوس 1207')), findsOneWidget);
  });

  testWidgets('Midterm exams without a committee say it is not set yet', (tester) async {
    await _open(tester, [_exam('m', 3)], (_) async => null);
    await _tab(tester, 'منتصف الفصل');
    expect(find.byKey(const ValueKey('exam-committee-pending')), findsOneWidget);
    expect(find.text('لم تحدد المدرسة لجنة الطالب ورقم جلوسه بعد.'), findsOneWidget);
    expect(find.byKey(const ValueKey('exam-seat')), findsNothing);
    // Quizzes: nothing about committees
    await _tab(tester, 'اختبار قصير');
    expect(find.byKey(const ValueKey('exam-committee-pending')), findsNothing);
  });

  testWidgets('an approved Final shows its score', (tester) async {
    await _open(tester, [_exam('f', 4, score: 80)], (_) async => const ChildCommittee(number: 1, seatNumber: 5));
    await _tab(tester, 'نهائي');
    expect(find.text('ناجح'), findsWidgets);
    expect(find.text('النتيجة لم تُعتمد بعد'), findsNothing);
  });
}
