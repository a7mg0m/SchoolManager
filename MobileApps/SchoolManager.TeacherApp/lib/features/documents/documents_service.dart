import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:http/http.dart' as http;

import '../../core/auth/auth_service.dart';
import '../../core/config.dart';
import '../../core/i18n/app_language.dart';

/// api/teacher-document TeacherDocumentType
enum DocumentKind {
  nationalId(1),
  certificate(2);

  const DocumentKind(this.value);
  final int value;
}

/// The teacher's national ID or one of their certificates (the file is downloaded separately)
class TeacherDocument {
  const TeacherDocument({
    required this.id,
    required this.kind,
    required this.title,
    required this.contentType,
    required this.uploadedOn,
  });

  final String id;
  final DocumentKind kind;

  /// The certificate's name (empty for the national ID)
  final String title;
  final String contentType;

  /// As sent by the server; changes when the school replaces the file
  final String uploadedOn;

  bool get isPdf => contentType == 'application/pdf';

  /// Changes when the file is replaced
  String get version => '$id|$uploadedOn';

  /// Null for a document type this version of the app does not know
  static TeacherDocument? fromJson(Map<String, dynamic> json) {
    final kind = DocumentKind.values.where((k) => k.value == json['type']).firstOrNull;
    if (kind == null) return null;
    return TeacherDocument(
      id: '${json['id'] ?? ''}',
      kind: kind,
      title: '${json['title'] ?? ''}'.trim(),
      contentType: '${json['contentType'] ?? ''}',
      uploadedOn: '${json['uploadedOn'] ?? ''}',
    );
  }
}

/// A request failed; [message] is ready to show
class DocumentsException implements Exception {
  const DocumentsException(this.message, {this.sessionExpired = false});
  final String message;
  final bool sessionExpired;

  @override
  String toString() => message;
}

/// The signed-in teacher's own national ID and certificates (the server knows who from the login).
/// Files are only kept in memory, never saved on the phone.
class DocumentsService {
  const DocumentsService();
  static const instance = DocumentsService();

  static const _path = '/api/teacher-document';

  Future<List<TeacherDocument>> getMine() async {
    final data = _data(await _send('GET', '$_path/my'));
    if (data is! List) throw _unexpected;
    return data.whereType<Map<String, dynamic>>().map(TeacherDocument.fromJson).nonNulls.toList();
  }

  Future<Uint8List> getFile(TeacherDocument document) async =>
      (await _send('GET', '$_path/${document.id}/file')).bodyBytes;

  /// A link that opens the file in the phone's browser; it works for two minutes
  Future<Uri> createLink(TeacherDocument document) async {
    final data = _data(await _send('POST', '$_path/${document.id}/link'));
    if (data is! String || !data.startsWith('/')) throw _unexpected;
    return Uri.parse('${AppConfig.apiBaseUrl}$data');
  }

  Future<http.Response> _send(String method, String path) async {
    final session = AuthService.instance.session;
    if (session == null) throw DocumentsException(_sessionEnded, sessionExpired: true);
    final uri = Uri.parse('${AppConfig.apiBaseUrl}$path');
    final headers = {'Authorization': 'Bearer ${session.token}'};

    final http.Response response;
    try {
      response = await (method == 'POST' ? http.post(uri, headers: headers) : http.get(uri, headers: headers))
          .timeout(AppConfig.requestTimeout);
    } on TimeoutException {
      throw DocumentsException(tr('انتهت مهلة الاتصال بالخادم.', 'The server took too long to respond.'));
    } catch (_) {
      throw DocumentsException(tr('تعذر الاتصال بالخادم.', 'Could not reach the server.'));
    }
    if (response.statusCode == 401) throw DocumentsException(_sessionEnded, sessionExpired: true);
    if (response.statusCode != 200) {
      throw DocumentsException(tr('تعذر تحميل المستندات.', 'Could not load the documents.'));
    }
    return response;
  }

  dynamic _data(http.Response response) {
    try {
      final decoded = jsonDecode(utf8.decode(response.bodyBytes));
      return decoded is Map<String, dynamic> ? decoded['data'] : null;
    } catch (_) {
      throw _unexpected;
    }
  }

  static DocumentsException get _unexpected =>
      DocumentsException(tr('استجابة غير متوقعة من الخادم.', 'Unexpected response from the server.'));
  static String get _sessionEnded =>
      tr('انتهت الجلسة، من فضلك سجّل الدخول مرة أخرى.', 'Your session has ended. Please sign in again.');
}
