import '../../core/i18n/app_language.dart';

/// A child's health insurance card (GET /api/student/my-children/{id}/health-insurance)
class HealthInsurance {
  const HealthInsurance({
    this.number = '',
    this.years = const [],
    this.schoolNameAr = '',
    this.schoolNameEn = '',
    this.schoolAddress = '',
    this.governorate = '',
    this.city = '',
    this.specialistClinic = '',
    this.hospital = '',
    this.principalName = '',
    this.branchManager = '',
    this.academicYearName = '',
  });

  /// Text: its zeros and separators are kept as on the card
  final String number;
  final List<String> years;
  final String schoolNameAr;
  final String schoolNameEn;
  final String schoolAddress;
  final String governorate;
  final String city;
  final String specialistClinic;
  final String hospital;
  final String principalName;
  final String branchManager;

  /// The child's own academic year (the school ID side of the card)
  final String academicYearName;

  String get schoolName => pickLang(schoolNameAr, schoolNameEn);

  factory HealthInsurance.fromJson(Map<String, dynamic> json) {
    final details = json['cardDetails'];
    final card = details is Map<String, dynamic> ? details : const <String, dynamic>{};
    final years = json['years'];
    String text(Object? value) => value is String ? value.trim() : '';
    return HealthInsurance(
      number: text(json['insuranceNumber']),
      years: years is List ? years.whereType<String>().toList() : const [],
      schoolNameAr: text(json['schoolNameAr']),
      schoolNameEn: text(json['schoolNameEn']),
      schoolAddress: text(json['schoolAddress']),
      governorate: text(json['governorate']),
      city: text(json['city']),
      specialistClinic: text(card['specialistClinic']),
      hospital: text(card['hospital']),
      principalName: text(json['principalName']),
      branchManager: text(card['insuranceBranchManager']),
      academicYearName: text(json['academicYearName']),
    );
  }
}
