import 'dart:async';
import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;

import '../../core/auth/auth_service.dart';
import '../../core/config.dart';
import '../../core/i18n/app_language.dart';

/// Complaint or suggestion (api/feedback FeedbackType)
enum FeedbackKind {
  complaint(1, 'شكوى', 'Complaint', Icons.report_problem_rounded, Color(0xFFD93025)),
  suggestion(2, 'اقتراح', 'Suggestion', Icons.lightbulb_rounded, Color(0xFF0EA5E9));

  const FeedbackKind(this.value, this._ar, this._en, this.icon, this.color);
  final int value;
  final String _ar;
  final String _en;
  final IconData icon;
  final Color color;
  String get label => tr(_ar, _en);

  static FeedbackKind from(Object? v) => (v is num ? v.toInt() : int.tryParse('$v')) == 2 ? suggestion : complaint;
}

/// Where the school is with it (api/feedback FeedbackStatus)
enum FeedbackState {
  newOne(1, 'جديدة', 'New', Color(0xFFF59E0B)),
  inProgress(2, 'قيد المتابعة', 'In progress', Color(0xFF2563EB)),
  resolved(3, 'تم الحل', 'Resolved', Color(0xFF16A34A)),
  closed(4, 'مغلقة', 'Closed', Color(0xFF64748B));

  const FeedbackState(this.value, this._ar, this._en, this.color);
  final int value;
  final String _ar;
  final String _en;
  final Color color;
  String get label => tr(_ar, _en);

  static FeedbackState from(Object? v) {
    final n = v is num ? v.toInt() : int.tryParse('$v');
    return FeedbackState.values.firstWhere((s) => s.value == n, orElse: () => FeedbackState.newOne);
  }
}

/// One complaint / suggestion I sent, with the school's reply
class FeedbackItem {
  const FeedbackItem({
    required this.id,
    required this.kind,
    required this.subject,
    required this.message,
    required this.state,
    required this.createdOn,
    this.studentName,
    this.reply,
    this.repliedAt,
  });

  final String id;
  final FeedbackKind kind;
  final String subject;
  final String message;
  final FeedbackState state;
  final DateTime createdOn;
  final String? studentName;
  final String? reply;
  final DateTime? repliedAt;

  bool get hasReply => (reply ?? '').trim().isNotEmpty;

  factory FeedbackItem.fromJson(Map<String, dynamic> json) {
    DateTime? date(Object? v) => v == null ? null : DateTime.tryParse('$v');
    String? text(Object? v) => (v as String?)?.trim().isNotEmpty == true ? (v as String).trim() : null;
    return FeedbackItem(
      id: '${json['id'] ?? ''}',
      kind: FeedbackKind.from(json['type']),
      subject: text(json['subject']) ?? '',
      message: text(json['message']) ?? '',
      state: FeedbackState.from(json['status']),
      createdOn: date(json['createdOn']) ?? DateTime.now(),
      studentName: text(json['studentName']),
      reply: text(json['reply']),
      repliedAt: date(json['repliedAt']),
    );
  }
}

/// A request failed; [message] is ready to show
class FeedbackException implements Exception {
  const FeedbackException(this.message, {this.sessionExpired = false});
  final String message;
  final bool sessionExpired;

  @override
  String toString() => message;
}

/// Complaints & suggestions of the signed-in parent / teacher / driver (the server knows who from the login)
class FeedbackService {
  FeedbackService._();
  static final instance = FeedbackService._();

  static const _path = '/api/feedback/my';

  Future<List<FeedbackItem>> getMine() async {
    final data = await _send('GET');
    if (data is! List) throw FeedbackException(tr('استجابة غير متوقعة من الخادم.', 'Unexpected response from the server.'));
    return data.whereType<Map<String, dynamic>>().map(FeedbackItem.fromJson).toList();
  }

  Future<FeedbackItem> submit({
    required FeedbackKind kind,
    required String subject,
    required String message,
    required String senderName,
    String? studentId,
    String? studentName,
    String? academicYearId,
  }) async {
    final data = await _send('POST', body: {
      'type': kind.value,
      'subject': subject.trim(),
      'message': message.trim(),
      'senderName': senderName,
      if (studentId != null && studentId.isNotEmpty) 'studentId': studentId,
      if (studentName != null && studentName.isNotEmpty) 'studentName': studentName,
      if (academicYearId != null && academicYearId.isNotEmpty) 'academicYearId': academicYearId,
    });
    if (data is! Map<String, dynamic>) {
      throw FeedbackException(tr('استجابة غير متوقعة من الخادم.', 'Unexpected response from the server.'));
    }
    return FeedbackItem.fromJson(data);
  }

  Future<dynamic> _send(String method, {Map<String, dynamic>? body}) async {
    final session = AuthService.instance.session;
    if (session == null) throw FeedbackException(_sessionEnded, sessionExpired: true);
    final uri = Uri.parse('${AppConfig.apiBaseUrl}$_path');
    final headers = {
      'Accept': 'application/json',
      'Authorization': 'Bearer ${session.token}',
      if (body != null) 'Content-Type': 'application/json',
    };

    final http.Response response;
    try {
      response = await (method == 'POST'
              ? http.post(uri, headers: headers, body: jsonEncode(body))
              : http.get(uri, headers: headers))
          .timeout(AppConfig.requestTimeout);
    } on TimeoutException {
      throw FeedbackException(tr('انتهت مهلة الاتصال بالخادم.', 'The server took too long to respond.'));
    } catch (_) {
      throw FeedbackException(tr('تعذر الاتصال بالخادم.', 'Could not reach the server.'));
    }

    if (response.statusCode == 401) throw FeedbackException(_sessionEnded, sessionExpired: true);
    if (response.statusCode != 200) {
      throw FeedbackException(method == 'POST'
          ? tr('تعذر إرسال الرسالة، حاول مرة أخرى.', 'Could not send it. Please try again.')
          : tr('تعذر تحميل الشكاوى والمقترحات.', 'Could not load your complaints and suggestions.'));
    }
    try {
      final decoded = jsonDecode(utf8.decode(response.bodyBytes));
      return decoded is Map<String, dynamic> ? decoded['data'] : null;
    } catch (_) {
      throw FeedbackException(tr('استجابة غير متوقعة من الخادم.', 'Unexpected response from the server.'));
    }
  }

  static String get _sessionEnded => tr('انتهت الجلسة، من فضلك سجّل الدخول مرة أخرى.', 'Your session has ended. Please sign in again.');
}
