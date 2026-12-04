import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:smart_school_parent/core/auth/auth_service.dart';
import 'package:smart_school_parent/core/theme/app_theme.dart';
import 'package:smart_school_parent/features/children/children_service.dart';
import 'package:smart_school_parent/features/documents/documents_screen.dart';
import 'package:smart_school_parent/features/documents/documents_service.dart';
import 'package:smart_school_parent/features/documents/health_insurance.dart';

// Made-up data only
const _child = Child(
  id: 'child-1', fullNameAr: 'طالب تجريبي', fullNameEn: 'Test Student', gender: 'Male',
  stageName: '', gradeName: '', sectionName: '',
);

class _NoDocuments extends DocumentsService {
  @override
  Future<List<FamilyDocument>> getMine() async => [];

  @override
  Future<HealthInsurance?> getHealthInsurance(String childId) async => null;
}

/// A token that has not expired (only `exp` is read by the app)
String _token() {
  String part(Map<String, Object> m) => base64Url.encode(utf8.encode(jsonEncode(m))).replaceAll('=', '');
  final exp = DateTime.now().add(const Duration(days: 1)).millisecondsSinceEpoch ~/ 1000;
  return '${part({'alg': 'none'})}.${part({'exp': exp})}.x';
}

Future<void> _signIn({String? studentId}) async {
  SharedPreferences.setMockInitialValues({
    'auth_session': jsonEncode(AuthSession(
      userId: 'u1', loginName: 'kid.test', token: _token(), firstName: 'طالب', lastName: 'تجريبي',
      parentId: 'p1', studentId: studentId,
    ).toJson()),
  });
  await AuthService.instance.restoreSession();
}

Future<void> _openDocuments(WidgetTester tester) async {
  tester.view.physicalSize = const Size(1200, 4000);
  addTearDown(tester.view.resetPhysicalSize);
  await tester.pumpWidget(MaterialApp(
    theme: AppTheme.light,
    home: Directionality(
      textDirection: TextDirection.rtl,
      child: DocumentsScreen(child: _child, service: _NoDocuments(), loadSchoolInfo: () async => null),
    ),
  ));
  await tester.pumpAndSettle();
}

void main() {
  test('the login result says when it is a student', () {
    final student = AuthSession.fromLoginResult({
      'userId': 's1', 'loginName': 'kid.test', 'token': 't',
      'userProfile': {'firstName': 'طالب', 'parentId': 'p1', 'studentId': 's1'},
    });
    expect(student.isStudent, isTrue);
    expect(student.parentId, 'p1');
    final parent = AuthSession.fromLoginResult({
      'userId': 'p1', 'loginName': 'parent.test', 'token': 't',
      'userProfile': {'firstName': 'ولي', 'parentId': 'p1'},
    });
    expect(parent.isStudent, isFalse);
    // Saved and restored with the student id
    expect(AuthSession.fromJson(student.toJson()).studentId, 's1');
    expect(AuthSession.fromJson(parent.toJson()).isStudent, isFalse);
  });

  testWidgets('a student does not see the parent ID card', (tester) async {
    await _signIn(studentId: 'child-1');
    await _openDocuments(tester);
    expect(find.text('بطاقة هوية ولي الأمر'), findsNothing);
    expect(find.text('شهادة الميلاد'), findsOneWidget);
    expect(find.text('الصورة الشخصية'), findsOneWidget);
  });

  testWidgets('a parent still sees the parent ID card', (tester) async {
    await _signIn();
    await _openDocuments(tester);
    expect(find.text('بطاقة هوية ولي الأمر'), findsOneWidget);
  });
}
