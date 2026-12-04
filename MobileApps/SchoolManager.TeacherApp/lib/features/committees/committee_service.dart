import 'dart:async';
import 'dart:convert';

import 'package:flutter/painting.dart';
import 'package:http/http.dart' as http;

import '../../core/auth/auth_service.dart';
import '../../core/config.dart';
import '../../core/i18n/app_language.dart';

/// A student's attendance at a Midterm / Final exam (ExamAttendanceStatus on the API)
enum CommitteeAttendance {
  present(1),
  late(3),
  absent(2),
  excused(4);

  const CommitteeAttendance(this.value);
  final int value;

  static CommitteeAttendance? from(Object? value) =>
      CommitteeAttendance.values.where((s) => '${s.value}' == '$value' || s.name == '$value'.toLowerCase()).firstOrNull;

  /// Absent / excused students have no check-in or check-out time
  bool get isAway => this == absent || this == excused;

  String get label => switch (this) {
        present => tr('حاضر', 'Present'),
        late => tr('متأخر', 'Late'),
        absent => tr('غائب', 'Absent'),
        excused => tr('معذور', 'Excused'),
      };

  Color get color => switch (this) {
        present => const Color(0xFF14916A),
        late => const Color(0xFFD08A00),
        absent => const Color(0xFFD64545),
        excused => const Color(0xFF6B7A90),
      };
}

/// Midterm / Final / Second final (ExamType 3 / 4 / 5)
String committeeExamType(Object? value) => switch ('$value') {
      '3' => tr('امتحان نصف العام', 'Midterm exam'),
      '4' => tr('امتحان نهاية العام', 'Final exam'),
      '5' => tr('الدور الثاني', 'Second final'),
      _ => tr('امتحان', 'Exam'),
    };

/// Minutes since midnight from "HH:mm[:ss]", or null
int? committeeMinutes(Object? value) {
  final parts = '${value ?? ''}'.split(':');
  if (parts.length < 2) return null;
  final h = int.tryParse(parts[0]), m = int.tryParse(parts[1]);
  return h == null || m == null ? null : h * 60 + m;
}

/// "HH:mm:00" for the API
String committeeApiTime(int minutes) =>
    '${(minutes ~/ 60).toString().padLeft(2, '0')}:${(minutes % 60).toString().padLeft(2, '0')}:00';

/// "9:30 ص" / "9:30 AM"
String committeeClock(int minutes) {
  final h = minutes ~/ 60, m = (minutes % 60).toString().padLeft(2, '0');
  final hour = h % 12 == 0 ? 12 : h % 12;
  return AppLanguage.instance.isEnglish ? '$hour:$m ${h < 12 ? 'AM' : 'PM'}' : '$hour:$m ${h < 12 ? 'ص' : 'م'}';
}

/// "2026-12-02"
String committeeDate(DateTime d) =>
    '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

String _name(Map<String, dynamic> json, String ar, String en) {
  final a = '${json[ar] ?? ''}'.trim(), e = '${json[en] ?? ''}'.trim();
  return AppLanguage.instance.isEnglish ? (e.isEmpty ? a : e) : (a.isEmpty ? e : a);
}

/// A committee the teacher supervises for one exam (GET api/exam-committee/my)
class MyCommittee {
  const MyCommittee({
    required this.examId,
    required this.committeeId,
    required this.examType,
    required this.subject,
    required this.examDate,
    required this.start,
    required this.end,
    required this.committeeNumber,
    required this.location,
    required this.schoolName,
    required this.isHead,
    required this.studentCount,
    required this.recordedCount,
  });

  final String examId;
  final String committeeId;
  final Object? examType;
  final String subject;
  final String examDate;
  final int start;
  final int end;
  final int committeeNumber;
  final String location;
  final String schoolName;

  /// Head of the committee (else a proctor)
  final bool isHead;
  final int studentCount;
  final int recordedCount;

  factory MyCommittee.fromJson(Map<String, dynamic> json) => MyCommittee(
        examId: '${json['examId'] ?? ''}',
        committeeId: '${json['committeeId'] ?? ''}',
        examType: json['examType'],
        subject: _name(json, 'subjectNameAr', 'subjectNameEn'),
        examDate: '${json['examDate'] ?? ''}'.split('T').first,
        start: committeeMinutes(json['startTime']) ?? 0,
        end: committeeMinutes(json['endTime']) ?? 0,
        committeeNumber: (json['committeeNumber'] as num?)?.toInt() ?? 0,
        location: '${json['location'] ?? ''}'.trim(),
        schoolName: '${json['schoolName'] ?? ''}'.trim(),
        isHead: '${json['role']}' == '1',
        studentCount: (json['studentCount'] as num?)?.toInt() ?? 0,
        recordedCount: (json['recordedCount'] as num?)?.toInt() ?? 0,
      );
}

/// A student on the attendance sheet, with what is saved
class SheetStudent {
  const SheetStudent({
    required this.studentId,
    required this.name,
    this.seatNumber,
    this.status,
    this.checkIn,
    this.checkOut,
    this.notes = '',
  });

  final String studentId;
  final String name;
  final int? seatNumber;
  final CommitteeAttendance? status;

  /// Minutes since midnight
  final int? checkIn;
  final int? checkOut;
  final String notes;

  factory SheetStudent.fromJson(Map<String, dynamic> json) => SheetStudent(
        studentId: '${json['studentId'] ?? ''}',
        name: _name(json, 'nameAr', 'nameEn'),
        seatNumber: (json['seatNumber'] as num?)?.toInt(),
        status: CommitteeAttendance.from(json['status']),
        checkIn: committeeMinutes(json['checkInTime']),
        checkOut: committeeMinutes(json['checkOutTime']),
        notes: '${json['notes'] ?? ''}'.trim(),
      );
}

/// A committee's students for one exam (GET api/exam-committee/exam/{examId}/committee/{committeeId}/sheet)
class CommitteeSheet {
  const CommitteeSheet({
    required this.examType,
    required this.examDate,
    required this.start,
    required this.end,
    required this.committeeNumber,
    required this.location,
    required this.schoolName,
    required this.proctors,
    required this.namesUnavailable,
    required this.students,
  });

  final Object? examType;
  final String examDate;
  final int start;
  final int end;
  final int committeeNumber;
  final String location;
  final String schoolName;
  final List<String> proctors;

  /// The names could not be loaded (the seat numbers still show)
  final bool namesUnavailable;
  final List<SheetStudent> students;

  factory CommitteeSheet.fromJson(Map<String, dynamic> json) => CommitteeSheet(
        examType: json['examType'],
        examDate: '${json['examDate'] ?? ''}'.split('T').first,
        start: committeeMinutes(json['startTime']) ?? 0,
        end: committeeMinutes(json['endTime']) ?? 0,
        committeeNumber: (json['committeeNumber'] as num?)?.toInt() ?? 0,
        location: '${json['location'] ?? ''}'.trim(),
        schoolName: '${json['schoolName'] ?? ''}'.trim(),
        proctors: [
          for (final p in (json['proctors'] as List? ?? const []).whereType<Map<String, dynamic>>()) '${p['proctorName'] ?? ''}'.trim(),
        ],
        namesUnavailable: json['namesUnavailable'] == true,
        students: (json['students'] as List? ?? const []).whereType<Map<String, dynamic>>().map(SheetStudent.fromJson).toList(),
      );
}

/// One student's attendance to save
class AttendanceEntry {
  const AttendanceEntry({required this.studentId, required this.status, this.checkIn, this.checkOut, this.notes = ''});

  final String studentId;
  final CommitteeAttendance status;
  final int? checkIn;
  final int? checkOut;
  final String notes;

  Map<String, Object?> toJson() => {
        'studentId': studentId,
        'status': status.value,
        'checkInTime': checkIn == null ? null : committeeApiTime(checkIn!),
        'checkOutTime': checkOut == null ? null : committeeApiTime(checkOut!),
        'notes': notes.trim().isEmpty ? null : notes.trim(),
      };
}

/// A committee call failed; [message] is ready to show
class CommitteeException implements Exception {
  const CommitteeException(this.message, {this.sessionExpired = false});
  final String message;
  final bool sessionExpired;

  @override
  String toString() => message;
}

/// The exam committees the signed-in teacher supervises (the server knows who from the login)
class CommitteeService {
  const CommitteeService();
  static const instance = CommitteeService();

  static const _path = '/api/exam-committee';

  Future<List<MyCommittee>> getMine(DateTime date) async {
    final data = await _send('GET', '$_path/my?date=${committeeDate(date)}',
        fallback: tr('تعذر تحميل اللجان.', 'Could not load the committees.'));
    return data is List ? data.whereType<Map<String, dynamic>>().map(MyCommittee.fromJson).toList() : const [];
  }

  Future<CommitteeSheet> getSheet(String examId, String committeeId) async {
    final data = await _send('GET', '$_path/exam/${Uri.encodeComponent(examId)}/committee/${Uri.encodeComponent(committeeId)}/sheet',
        fallback: tr('تعذر تحميل كشف الحضور.', 'Could not load the attendance sheet.'));
    if (data is! Map<String, dynamic>) {
      throw CommitteeException(tr('استجابة غير متوقعة من الخادم.', 'Unexpected response from the server.'));
    }
    return CommitteeSheet.fromJson(data);
  }

  Future<void> saveAttendance(String examId, String committeeId, List<AttendanceEntry> entries) async {
    await _send('POST', '$_path/exam/${Uri.encodeComponent(examId)}/committee/${Uri.encodeComponent(committeeId)}/attendance',
        body: [for (final e in entries) e.toJson()], fallback: tr('تعذر حفظ الحضور.', 'Could not save the attendance.'));
  }

  Future<Object?> _send(String method, String path, {Object? body, required String fallback}) async {
    final session = AuthService.instance.session;
    if (session == null || session.isExpired) throw CommitteeException(_sessionEnded, sessionExpired: true);
    final uri = Uri.parse('${AppConfig.apiBaseUrl}$path');
    final headers = {
      'Accept': 'application/json',
      'Content-Type': 'application/json',
      'Authorization': 'Bearer ${session.token}',
    };

    final http.Response response;
    try {
      response = await (method == 'POST' ? http.post(uri, headers: headers, body: jsonEncode(body)) : http.get(uri, headers: headers))
          .timeout(AppConfig.requestTimeout);
    } on TimeoutException {
      throw CommitteeException(tr('انتهت مهلة الاتصال بالخادم.', 'The server took too long to respond.'));
    } catch (_) {
      throw CommitteeException(tr('تعذر الاتصال بالخادم.', 'Could not reach the server.'));
    }

    Map<String, dynamic>? decoded;
    try {
      final json = jsonDecode(utf8.decode(response.bodyBytes));
      if (json is Map<String, dynamic>) decoded = json;
    } catch (_) {}

    if (response.statusCode == 401) throw CommitteeException(_sessionEnded, sessionExpired: true);
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw CommitteeException(errorText('${decoded?['message'] ?? ''}') ??
          (response.statusCode == 503
              ? tr('الخدمة غير متاحة حالياً، حاول بعد قليل.', 'The service is not available right now. Please try again shortly.')
              : fallback));
    }
    return decoded?['data'];
  }

  static String get _sessionEnded => tr('انتهت الجلسة، من فضلك سجّل الدخول مرة أخرى.', 'Your session has ended. Please sign in again.');

  /// API error keys (ExamCommitteesController)
  static String? errorText(String key) => switch (key) {
        'NotAProctor' => tr('هذا الحساب غير مرتبط بمعلم.', 'This account is not linked to a teacher.'),
        'NotAllowed' => tr('لست ملاحظاً في هذه اللجنة لهذا الامتحان.', 'You are not a proctor of this committee for this exam.'),
        'StudentNotInCommittee' => tr('أحد الطلاب ليس في هذه اللجنة.', 'One of the students is not in this committee.'),
        'CheckOutBeforeCheckIn' => tr('وقت الانصراف يجب أن يكون بعد وقت الحضور.', 'The check-out time must be after the check-in time.'),
        'CheckInRequired' => tr('أدخل وقت الحضور قبل الانصراف.', 'Enter the check-in time before the check-out time.'),
        'AbsentHasTimes' => tr('الغائب أو المعذور ليس له وقت حضور أو انصراف.', 'An absent or excused student has no times.'),
        'NotesTooLong' => tr('الملاحظات طويلة جداً.', 'The notes are too long.'),
        'DuplicateStudent' => tr('طالب مكرر في القائمة.', 'A student is listed twice.'),
        'ExamNotFound' => tr('الامتحان غير موجود.', 'The exam was not found.'),
        'CommitteeNotFound' => tr('اللجنة غير موجودة.', 'The committee was not found.'),
        'StudentsUnavailable' => tr('تعذر تحميل الطلاب، حاول بعد قليل.', 'The students could not be loaded. Try again shortly.'),
        _ => null,
      };
}

/// The calls the committee screens make; tests pass their own
class CommitteeApi {
  const CommitteeApi({this.loadMine, this.loadSheet, this.save, this.now});

  final Future<List<MyCommittee>> Function(DateTime date)? loadMine;
  final Future<CommitteeSheet> Function(String examId, String committeeId)? loadSheet;
  final Future<void> Function(String examId, String committeeId, List<AttendanceEntry> entries)? save;

  /// The time now (tests pass a fixed one)
  final DateTime Function()? now;

  DateTime get clock => (now ?? DateTime.now)();

  Future<List<MyCommittee>> mine(DateTime date) => (loadMine ?? CommitteeService.instance.getMine)(date);

  Future<CommitteeSheet> sheet(String examId, String committeeId) =>
      (loadSheet ?? CommitteeService.instance.getSheet)(examId, committeeId);

  Future<void> saveAttendance(String examId, String committeeId, List<AttendanceEntry> entries) =>
      (save ?? CommitteeService.instance.saveAttendance)(examId, committeeId, entries);
}
