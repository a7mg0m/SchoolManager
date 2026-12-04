import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Management Components
import { StagesComponent } from './management/stages/stages';
import { GradesComponent } from './management/grades/grades';
import { AcademicYearListComponent } from './management/academic-years/academic-year-list.component';
import { AcademicYearSaveComponent } from './management/academic-years/academic-year-save.component';
import { SchoolInfoComponent } from './management/school-info/school-info.component';
import { SchoolAlbumComponent } from './management/school-info/school-album.component';
import { SchoolLocationMapComponent } from './management/school-info/school-location-map.component';
import { SectionListComponent } from './management/sections/section-list.component';
import { SectionSaveComponent } from './management/sections/section-save.component';
import { TeacherListComponent } from './management/teachers/teacher-list.component';
import { TeacherSaveComponent } from './management/teachers/teacher-save.component';
import { TeacherDocumentsComponent } from './management/teachers/teacher-documents.component';
import { SubjectListComponent } from './management/subjects/subject-list.component';
import { SubjectSaveComponent } from './management/subjects/subject-save.component';
import { ParentListComponent } from './management/parents/parent-list.component';
import { ParentSaveComponent } from './management/parents/parent-save.component';
import { TimetableListComponent } from './management/timetables/timetable-list.component';
import { TimetableSaveComponent } from './management/timetables/timetable-save.component';
import { StudentListComponent } from './management/students/student-list.component';
import { SectionAssignmentComponent } from './management/section-assignment/section-assignment.component';
import { StudentProfileComponent } from './management/students/student-profile.component';
import { StudentWeekComponent } from './management/students/student-week.component';
import { StudentExamsComponent } from './management/students/student-exams.component';
import { StudentInsuranceComponent } from './management/students/student-insurance.component';
import { InsuranceCardComponent } from './management/students/insurance-card.component';

/** The /management/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'school-info', component: SchoolInfoComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'stages', component: StagesComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'grades', component: GradesComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'academic-years', component: AcademicYearListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'academic-years/save', component: AcademicYearSaveComponent, data: {extraParameter: 'managementMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'academic-years/save/:id', component: AcademicYearSaveComponent, data: {extraParameter: 'managementMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'sections', component: SectionListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'sections/save', component: SectionSaveComponent, data: {extraParameter: 'managementMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'sections/save/:id', component: SectionSaveComponent, data: {extraParameter: 'managementMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'teachers', component: TeacherListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'teachers/save', component: TeacherSaveComponent, data: {extraParameter: 'managementMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'teachers/save/:id', component: TeacherSaveComponent, data: {extraParameter: 'managementMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'subjects', component: SubjectListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'subjects/save', component: SubjectSaveComponent, data: {extraParameter: 'managementMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'subjects/save/:id', component: SubjectSaveComponent, data: {extraParameter: 'managementMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'students', component: StudentListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'section-assignment', component: SectionAssignmentComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'students/:id', component: StudentProfileComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'parents', component: ParentListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'parents/save', component: ParentSaveComponent, data: {extraParameter: 'managementMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'parents/save/:id', component: ParentSaveComponent, data: {extraParameter: 'managementMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'timetables', component: TimetableListComponent, data: {extraParameter: 'managementMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'timetables/save', component: TimetableSaveComponent, data: {extraParameter: 'managementMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'timetables/save/:id', component: TimetableSaveComponent, data: {extraParameter: 'managementMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    StagesComponent,
    GradesComponent,
    AcademicYearListComponent,
    AcademicYearSaveComponent,
    SchoolInfoComponent,
    SchoolAlbumComponent,
    SchoolLocationMapComponent,
    SectionListComponent,
    SectionSaveComponent,
    TeacherListComponent,
    TeacherDocumentsComponent,
    TeacherSaveComponent,
    SubjectListComponent,
    SubjectSaveComponent,
    ParentListComponent,
    ParentSaveComponent,
    TimetableListComponent,
    TimetableSaveComponent,
    StudentListComponent,
    SectionAssignmentComponent,
    StudentProfileComponent,
    StudentWeekComponent,
    StudentExamsComponent,
    StudentInsuranceComponent,
    InsuranceCardComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    StagesComponent,
    GradesComponent,
    AcademicYearListComponent,
    AcademicYearSaveComponent,
    SchoolInfoComponent,
    SectionListComponent,
    SectionSaveComponent,
    TeacherListComponent,
    TeacherSaveComponent,
    SubjectListComponent,
    SubjectSaveComponent,
    ParentListComponent,
    ParentSaveComponent,
    TimetableListComponent,
    TimetableSaveComponent,
    StudentListComponent,
    SectionAssignmentComponent,
    StudentProfileComponent
  ]
})
export class ManagementModule { }
