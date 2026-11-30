import 'dart:async';
import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;

import '../../core/auth/auth_service.dart';
import '../../core/config.dart';
import '../../core/i18n/app_language.dart';
import 'health_insurance.dart';

/// api/family-document FamilyDocumentType
enum DocumentKind {
  parentNationalId(1),
  birthCertificate(2),
  personalImage(3);

  const DocumentKind(this.value);
  final int value;
}

/// A document of the parent or of one of their children (the file is downloaded separately)
class FamilyDocument {
  const FamilyDocument({
    required this.id,
    required this.ownerId,
    required this.kind,
    required this.contentType,
    required this.uploadedOn,
  });

  final String id;

  /// The parent for the national ID, the child for the others
  final String ownerId;
  final DocumentKind kind;
  final String contentType;

  /// As sent by the server; changes when the school replaces the file
  final String uploadedOn;

  bool get isPdf => contentType == 'application/pdf';

  /// Changes when the file is replaced
  String get version => '$id|$uploadedOn';

  /// Null for a document type this version of the app does not know
  static FamilyDocument? fromJson(Map<String, dynamic> json) {
    final kind = DocumentKind.values.where((k) => k.value == json['type']).firstOrNull;
    if (kind == null) return null;
    return FamilyDocument(
      id: '${json['id'] ?? ''}',
      ownerId: '${json['ownerId'] ?? ''}',
      kind: kind,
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

/// The signed-in parent's ID and their children's documents (the server knows who from the login).
/// Files are only kept in memory, never saved on the phone.
class DocumentsService {
  const DocumentsService();
  static const instance = DocumentsService();

  static const _path = '/api/family-document';

  Future<List<FamilyDocument>> getMine() async {
    final data = _data(await _send('GET', '$_path/my'));
    if (data is! List) throw _unexpected;
    return data.whereType<Map<String, dynamic>>().map(FamilyDocument.fromJson).nonNulls.toList();
  }

  /// The child's health insurance card; null when the school has not added it
  Future<HealthInsurance?> getHealthInsurance(String childId) async {
    final data = _data(await _send('GET', '/api/student/my-children/${Uri.encodeComponent(childId)}/health-insurance'));
    if (data == null) return null;
    if (data is! Map<String, dynamic>) throw _unexpected;
    return HealthInsurance.fromJson(data);
  }

  Future<Uint8List> getFile(FamilyDocument document) async =>
      (await _send('GET', '$_path/${document.id}/file')).bodyBytes;

  /// A link that opens the file in the phone's browser; it works for two minutes
  Future<Uri> createLink(FamilyDocument document) async {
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

/// The children's personal images, shown as their avatars. Kept in memory for the signed-in account only.
class ChildPhotos extends ChangeNotifier {
  ChildPhotos._();
  static final instance = ChildPhotos._();

  final Map<String, ({String version, Uint8List bytes})> _photos = {};
  String? _token;

  /// The child's picture; null when there is none (or another account signed in)
  Uint8List? of(String childId) =>
      _token != null && _token == AuthService.instance.session?.token ? _photos[childId]?.bytes : null;

  /// Loads new and replaced pictures and drops removed ones. Quiet: on failure the avatars stay as they are.
  Future<void> load() async {
    final token = AuthService.instance.session?.token;
    if (token != _token) {
      _photos.clear();
      _token = token;
      notifyListeners();
    }
    if (token == null) return;
    try {
      final images = (await DocumentsService.instance.getMine()).where((d) => d.kind == DocumentKind.personalImage).toList();
      if (_token != token) return;
      final owners = {for (final d in images) d.ownerId};
      _photos.removeWhere((childId, _) => !owners.contains(childId));
      for (final d in images) {
        if (_photos[d.ownerId]?.version == d.version) continue;
        final bytes = await DocumentsService.instance.getFile(d);
        // Another account signed in while it was downloading
        if (_token != token) return;
        _photos[d.ownerId] = (version: d.version, bytes: bytes);
      }
    } on DocumentsException {
      // Keep what is shown
    }
    notifyListeners();
  }
}
