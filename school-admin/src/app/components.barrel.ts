// Barrel file for all components to be used in routing
// This prevents circular dependencies while making components available to routing

// Dashboard components
export { HomeComponent } from './home/home';

// Management components
export { StagesComponent } from './management/stages/stages';
export { GradesComponent } from './management/grades/grades';
export { AcademicYearListComponent } from './management/academic-years/academic-year-list.component';
export { AcademicYearSaveComponent } from './management/academic-years/academic-year-save.component';
export { SchoolInfoComponent } from './management/school-info/school-info.component';
export { SectionListComponent } from './management/sections/section-list.component';
export { SectionSaveComponent } from './management/sections/section-save.component';
export { TeacherListComponent } from './management/teachers/teacher-list.component';
export { TeacherSaveComponent } from './management/teachers/teacher-save.component';
export { SubjectListComponent } from './management/subjects/subject-list.component';
export { SubjectSaveComponent } from './management/subjects/subject-save.component';
export { ParentListComponent } from './management/parents/parent-list.component';
export { ParentSaveComponent } from './management/parents/parent-save.component';
export { TimetableListComponent } from './management/timetables/timetable-list.component';
export { TimetableSaveComponent } from './management/timetables/timetable-save.component';
export { StudentListComponent } from './management/students/student-list.component';
export { SectionAssignmentComponent } from './management/section-assignment/section-assignment.component';
export { StudentProfileComponent } from './management/students/student-profile.component';
// Financial components
export { ExpenseCategoryListComponent } from './financial/expense-categories/expense-category-list.component';
export { ExpenseCategorySaveComponent } from './financial/expense-categories/expense-category-save.component';
export { RevenueCategoryListComponent } from './financial/revenue-categories/revenue-category-list.component';
export { RevenueCategorySaveComponent } from './financial/revenue-categories/revenue-category-save.component';
export { ExpenseListComponent } from './financial/expenses/expense-list.component';
export { ExpenseSaveComponent } from './financial/expenses/expense-save.component';
export { RevenueListComponent } from './financial/revenues/revenue-list.component';
export { RevenueSaveComponent } from './financial/revenues/revenue-save.component';
export { FeeListComponent } from './financial/fees/fee-list.component';
export { FeeSaveComponent } from './financial/fees/fee-save.component';
export { StudentFeeListComponent } from './financial/student-fees/student-fee-list.component';
export { StudentFeeAssignComponent } from './financial/student-fees/student-fee-assign.component';
// Notification components
export { SchoolEventListComponent } from './notification/school-events/school-event-list.component';
export { FeedbackListComponent } from './notification/feedback/feedback-list.component';
// Reports
export { StudentsStatusReportComponent } from './reports/students-status/students-status-report.component';
export { ExpensesReportComponent } from './reports/expenses/expenses-report.component';
export { IncomeReportComponent } from './reports/income/income-report.component';
export { AttendanceReportComponent } from './reports/attendance/attendance-report.component';
export { ReviewsReportComponent } from './reports/reviews/reviews-report.component';
export { ExamResultsReportComponent } from './reports/exam-results/exam-results-report.component';
export { TransportReportComponent } from './reports/transport/transport-report.component';
export { SchoolEventAttendanceComponent } from './notification/school-events/school-event-attendance.component';
export { SchoolEventSaveComponent } from './notification/school-events/school-event-save.component';
export { NotificationListComponent } from './notification/notifications/notification-list.component';
export { NotificationSaveComponent } from './notification/notifications/notification-save.component';
export { NotificationTargetsComponent } from './notification/notifications/notification-targets.component';

// Exam components
export { ExamListComponent } from './exam/exams/exam-list.component';
export { ExamSaveComponent } from './exam/exams/exam-save.component';
export { ExamResultsComponent } from './exam/exam-results/exam-results.component';
export { CommitteeListComponent } from './exam/committees/committee-list.component';
export { CommitteeDetailsComponent } from './exam/committees/committee-details.component';
export { ExamCommitteesComponent } from './exam/committees/exam-committees.component';
export { AttendanceSheetComponent } from './exam/committees/attendance-sheet.component';
export { MyCommitteesComponent } from './exam/committees/my-committees.component';
export { StudentPromotionComponent } from './exam/promotion/student-promotion.component';

// Users components
export { EmployeeGroupListComponent } from './users/employee-groups/employee-group-list.component';
export { EmployeeGroupSaveComponent } from './users/employee-groups/employee-group-save.component';
export { EmployeeListComponent } from './users/employees/employee-list.component';
export { EmployeeSaveComponent } from './users/employees/employee-save.component';
export { MyProfileComponent } from './users/my-profile/my-profile.component';
export { GroupPermissionsComponent } from './users/group-permissions/group-permissions.component';

// Clinic
export { VaccineListComponent } from './clinic/vaccines/vaccine-list.component';
export { VaccineSaveComponent } from './clinic/vaccines/vaccine-save.component';
export { VaccinationCampaignListComponent } from './clinic/vaccination-campaigns/vaccination-campaign-list.component';
export { VaccinationCampaignSaveComponent } from './clinic/vaccination-campaigns/vaccination-campaign-save.component';
export { ClinicVisitListComponent } from './clinic/visits/clinic-visit-list.component';
export { ClinicVisitSaveComponent } from './clinic/visits/clinic-visit-save.component';
export { StudentClinicListComponent } from './clinic/students/student-clinic-list.component';
export { StudentClinicComponent } from './clinic/students/student-clinic.component';

// Attendance
export { DailyAttendanceListComponent } from './attendance/daily/daily-attendance-list.component';
export { StudentAttendanceComponent } from './attendance/student/student-attendance.component';
export { EvaluationListComponent } from './attendance/evaluations/evaluation-list.component';

// Transport
export { BusRouteListComponent } from './transport/routes/bus-route-list.component';
export { BusRouteSaveComponent } from './transport/routes/bus-route-save.component';
export { BusListComponent } from './transport/buses/bus-list.component';
export { BusSaveComponent } from './transport/buses/bus-save.component';
export { BusAssignmentListComponent } from './transport/assignments/bus-assignment-list.component';
export { BusAssignmentAssignComponent } from './transport/assignments/bus-assignment-assign.component';
export { TripListComponent } from './transport/trips/trip-list.component';
export { TripDetailsComponent } from './transport/trips/trip-details.component';
