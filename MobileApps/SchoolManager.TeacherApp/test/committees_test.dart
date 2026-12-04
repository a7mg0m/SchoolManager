import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:smart_school_teacher/features/committees/committee_screens.dart';
import 'package:smart_school_teacher/features/committees/committee_service.dart';

// Made-up data only
void _phoneSize(WidgetTester tester) {
  tester.view.physicalSize = const Size(1080, 2400);
  tester.view.devicePixelRatio = 2.6;
  addTearDown(tester.view.reset);
}

Widget _app(Widget screen) => MaterialApp(home: Directionality(textDirection: TextDirection.rtl, child: screen));

final _now = DateTime(2026, 12, 2, 9, 15);

MyCommittee _committee({String examId = 'e1', int start = 540, int recorded = 1}) => MyCommittee.fromJson({
      'examId': examId,
      'committeeId': 'c1',
      'examType': 4,
      'subjectNameAr': 'مادة تجريبية',
      'subjectNameEn': 'Test subject',
      'examDate': '2026-12-02',
      'startTime': '${(start ~/ 60).toString().padLeft(2, '0')}:00:00',
      'endTime': '11:00:00',
      'committeeNumber': 3,
      'location': 'مبنى تجريبي',
      'schoolName': 'مدرسة الاختبار',
      'role': 1,
      'studentCount': 2,
      'recordedCount': recorded,
    });

CommitteeSheet _sheet() => CommitteeSheet.fromJson({
      'examType': 4,
      'examDate': '2026-12-02',
      'startTime': '09:00:00',
      'endTime': '11:00:00',
      'committeeNumber': 3,
      'location': 'مبنى تجريبي',
      'schoolName': 'مدرسة الاختبار',
      'namesUnavailable': false,
      'proctors': [
        {'proctorName': 'معلم تجريبي'}
      ],
      'students': [
        {'studentId': 's1', 'nameAr': 'طالب تجريبي 1', 'nameEn': 'Test 1', 'seatNumber': 1001, 'status': 1, 'checkInTime': '09:00:00'},
        {'studentId': 's2', 'nameAr': 'طالب تجريبي 2', 'nameEn': 'Test 2', 'seatNumber': 1002, 'status': null},
      ],
    });

void main() {
  test('parses the API values', () {
    final c = _committee();
    expect(c.start, 540);
    expect(c.isHead, true);
    expect(committeeExamType(3), isNot(committeeExamType(4)));
    final s = _sheet();
    expect(s.students.first.status, CommitteeAttendance.present);
    expect(s.students.first.checkIn, 540);
    expect(s.students.last.status, isNull);
    expect(s.proctors, ['معلم تجريبي']);
    expect(CommitteeAttendance.from(2), CommitteeAttendance.absent);
    expect(committeeApiTime(545), '09:05:00');
    expect(committeeDate(DateTime(2026, 1, 5)), '2026-01-05');
    expect(
      const AttendanceEntry(studentId: 'x', status: CommitteeAttendance.late, checkIn: 560, notes: '  ').toJson(),
      {'studentId': 'x', 'status': 3, 'checkInTime': '09:20:00', 'checkOutTime': null, 'notes': null},
    );
  });

  testWidgets('my committees: today, sorted, other days, empty and errors', (tester) async {
    _phoneSize(tester);
    final asked = <String>[];
    var fail = false;
    final api = CommitteeApi(
      now: () => _now,
      loadMine: (date) async {
        asked.add(committeeDate(date));
        if (fail) throw const CommitteeException('تعذر تحميل اللجان.');
        return date.day == 2 ? [_committee(examId: 'late', start: 660), _committee(examId: 'early', start: 480)] : [];
      },
    );
    await tester.pumpWidget(_app(MyCommitteesScreen(api: api)));
    await tester.pumpAndSettle();
    expect(asked, ['2026-12-02']);
    expect(find.textContaining('اليوم'), findsOneWidget);
    expect(find.text('لجنة 3'), findsNWidgets(2));
    expect(find.text('رئيس لجنة'), findsNWidgets(2));
    expect(find.text('تم تسجيل حضور 1 من 2'), findsNWidgets(2));
    // The earlier exam first
    final early = tester.getTopLeft(find.byKey(const ValueKey('committee-early-c1'))).dy;
    final late = tester.getTopLeft(find.byKey(const ValueKey('committee-late-c1'))).dy;
    expect(early < late, true);

    await tester.tap(find.byKey(const ValueKey('day-next')));
    await tester.pumpAndSettle();
    expect(asked.last, '2026-12-03');
    expect(find.text('ليست لديك لجان امتحانات في هذا اليوم'), findsOneWidget);

    fail = true;
    await tester.tap(find.byKey(const ValueKey('day-previous')));
    await tester.pumpAndSettle();
    expect(asked.last, '2026-12-02');
    expect(find.text('تعذر تحميل اللجان.'), findsOneWidget);
    fail = false;
    await tester.tap(find.text('إعادة المحاولة'));
    await tester.pumpAndSettle();
    expect(find.text('لجنة 3'), findsNWidgets(2));
  });

  testWidgets('my committees: session ended', (tester) async {
    _phoneSize(tester);
    var ended = 0;
    await tester.pumpWidget(_app(MyCommitteesScreen(
      api: CommitteeApi(now: () => _now, loadMine: (_) async => throw const CommitteeException('x', sessionExpired: true)),
      onSessionExpired: () => ended++,
    )));
    await tester.pump();
    await tester.pump();
    expect(ended, 1);
  });

  testWidgets('sheet: statuses, all present, check-out, save only changes', (tester) async {
    _phoneSize(tester);
    final saved = <List<Map<String, Object?>>>[];
    var loads = 0;
    final api = CommitteeApi(
      now: () => _now,
      loadMine: (_) async => [_committee()],
      loadSheet: (examId, committeeId) async {
        expect([examId, committeeId], ['e1', 'c1']);
        loads++;
        return _sheet();
      },
      save: (examId, committeeId, entries) async => saved.add([for (final e in entries) e.toJson()]),
    );
    await tester.pumpWidget(_app(MyCommitteesScreen(api: api)));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('committee-e1-c1')));
    await tester.pumpAndSettle();

    expect(find.text('لجنة 3'), findsOneWidget);
    expect(find.text('1001'), findsOneWidget);
    expect(find.text('طالب تجريبي 2'), findsOneWidget);
    expect(find.textContaining('معلم تجريبي'), findsOneWidget);
    expect(find.text('حاضر: 1'), findsOneWidget);
    expect(find.text('لم يُسجل: 1'), findsOneWidget);
    // Nothing changed yet
    expect(find.byKey(const ValueKey('save-attendance')), findsNothing);

    // The rest present now (9:15); the one already present keeps 9:00
    await tester.tap(find.byKey(const ValueKey('all-present')));
    await tester.pumpAndSettle();
    expect(find.text('حاضر: 2'), findsOneWidget);
    expect(find.textContaining('9:15'), findsOneWidget);
    expect(find.text('حفظ (1)'), findsOneWidget);

    // The first: absent -> no time buttons
    await tester.tap(find.byKey(const ValueKey('status-s1-absent')));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('in-s1')), findsNothing);
    expect(find.text('غائب: 1'), findsOneWidget);
    expect(find.text('حفظ (2)'), findsOneWidget);

    // Notes for the second
    await tester.tap(find.byKey(const ValueKey('notes-s2')));
    await tester.pumpAndSettle();
    await tester.enterText(find.byKey(const ValueKey('notes-field')), 'ملاحظة تجريبية');
    await tester.tap(find.text('تم'));
    await tester.pumpAndSettle();
    expect(find.text('ملاحظة تجريبية'), findsOneWidget);

    await tester.tap(find.byKey(const ValueKey('save-attendance')));
    await tester.pumpAndSettle();
    expect(saved.single, [
      {'studentId': 's1', 'status': 2, 'checkInTime': null, 'checkOutTime': null, 'notes': null},
      {'studentId': 's2', 'status': 1, 'checkInTime': '09:15:00', 'checkOutTime': null, 'notes': 'ملاحظة تجريبية'},
    ]);
    expect(find.text('تم حفظ الحضور'), findsOneWidget);
    expect(loads, 2);
  });

  testWidgets('sheet: check-out not after check-in is stopped; server errors shown; leaving asks', (tester) async {
    _phoneSize(tester);
    var saves = 0;
    var now = _now;
    final api = CommitteeApi(
      now: () => now,
      loadMine: (_) async => [_committee()],
      loadSheet: (_, _) async => _sheet(),
      save: (_, _, _) async {
        saves++;
        throw const CommitteeException('لست ملاحظاً في هذه اللجنة لهذا الامتحان.');
      },
    );
    await tester.pumpWidget(_app(MyCommitteesScreen(api: api)));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('committee-e1-c1')));
    await tester.pumpAndSettle();

    // Check-out now at 9:00 = the check-in time of the first: not set
    now = DateTime(2026, 12, 2, 9, 0);
    await tester.tap(find.byKey(const ValueKey('all-out')));
    await tester.pumpAndSettle();
    expect(find.byKey(const ValueKey('save-attendance')), findsNothing);

    now = DateTime(2026, 12, 2, 10, 45);
    await tester.tap(find.byKey(const ValueKey('all-out')));
    await tester.pumpAndSettle();
    expect(find.textContaining('10:45'), findsOneWidget);
    await tester.tap(find.byKey(const ValueKey('save-attendance')));
    await tester.pumpAndSettle();
    expect(saves, 1);
    expect(find.text('لست ملاحظاً في هذه اللجنة لهذا الامتحان.'), findsOneWidget);

    // Leaving with unsaved changes asks first
    final navigator = tester.state<NavigatorState>(find.byType(Navigator).first);
    navigator.maybePop();
    await tester.pumpAndSettle();
    expect(find.text('تغييرات غير محفوظة'), findsOneWidget);
    await tester.tap(find.text('البقاء'));
    await tester.pumpAndSettle();
    expect(find.text('طالب تجريبي 1'), findsOneWidget);
    navigator.maybePop();
    await tester.pumpAndSettle();
    await tester.tap(find.text('خروج'));
    await tester.pumpAndSettle();
    expect(find.text('طالب تجريبي 1'), findsNothing);
    expect(find.byKey(const ValueKey('committee-e1-c1')), findsOneWidget);
  });

  testWidgets('sheet: the same check-out rule before sending', (tester) async {
    _phoneSize(tester);
    var saves = 0;
    final sheet = CommitteeSheet.fromJson({
      'examType': 3,
      'committeeNumber': 1,
      'students': [
        {'studentId': 's1', 'nameAr': 'طالب تجريبي', 'seatNumber': 5, 'status': 1, 'checkInTime': '10:00:00'},
      ],
    });
    await tester.pumpWidget(_app(CommitteeSheetScreen(
      examId: 'e',
      committeeId: 'c',
      title: 'مادة',
      api: CommitteeApi(
        now: () => _now,
        loadSheet: (_, _) async => sheet,
        save: (_, _, _) async => saves++,
      ),
    )));
    await tester.pumpAndSettle();
    // Late instead of present, then a check-out time before the check-in through the picker
    await tester.tap(find.byKey(const ValueKey('status-s1-late')));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('out-s1')));
    await tester.pumpAndSettle();
    // The picker opens at 9:15 (now); accept it
    await tester.tap(find.text('OK'));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('save-attendance')));
    await tester.pumpAndSettle();
    expect(saves, 0);
    expect(find.textContaining('وقت الانصراف يجب أن يكون بعد وقت الحضور'), findsOneWidget);
  });
}
