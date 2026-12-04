import 'package:flutter/material.dart';

import '../../core/i18n/app_language.dart';
import '../../core/theme/app_theme.dart';
import 'committee_service.dart';

/// The Midterm / Final committees the teacher supervises on a day (today first)
class MyCommitteesScreen extends StatefulWidget {
  const MyCommitteesScreen({super.key, this.api = const CommitteeApi(), this.onSessionExpired});

  final CommitteeApi api;
  final VoidCallback? onSessionExpired;

  @override
  State<MyCommitteesScreen> createState() => _MyCommitteesScreenState();
}

class _MyCommitteesScreenState extends State<MyCommitteesScreen> {
  late DateTime _day;
  List<MyCommittee>? _committees;
  String? _error;
  int _request = 0;

  @override
  void initState() {
    super.initState();
    final now = widget.api.clock;
    _day = DateTime(now.year, now.month, now.day);
    _load();
  }

  bool get _isToday {
    final now = widget.api.clock;
    return _day == DateTime(now.year, now.month, now.day);
  }

  Future<void> _load() async {
    final request = ++_request;
    setState(() => _error = null);
    try {
      final committees = await widget.api.mine(_day);
      if (!mounted || request != _request) return;
      committees.sort((a, b) => a.start.compareTo(b.start));
      setState(() => _committees = committees);
    } on CommitteeException catch (e) {
      if (!mounted || request != _request) return;
      if (e.sessionExpired && widget.onSessionExpired != null) {
        widget.onSessionExpired!();
        return;
      }
      setState(() {
        _committees = null;
        _error = e.message;
      });
    }
  }

  void _moveDay(int days) {
    setState(() {
      _day = DateTime(_day.year, _day.month, _day.day + days);
      _committees = null;
    });
    _load();
  }

  Future<void> _pickDay() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _day,
      firstDate: DateTime(_day.year - 1),
      lastDate: DateTime(_day.year + 1, 12, 31),
    );
    if (picked == null || picked == _day) return;
    setState(() {
      _day = picked;
      _committees = null;
    });
    _load();
  }

  Future<void> _open(MyCommittee committee) async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => CommitteeSheetScreen(
        examId: committee.examId,
        committeeId: committee.committeeId,
        title: committee.subject,
        api: widget.api,
        onSessionExpired: widget.onSessionExpired,
      ),
    ));
    if (mounted) _load(); // the recorded count may have changed
  }

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    final committees = _committees;
    return Scaffold(
      appBar: AppBar(
        title: Text(tr('لجاني', 'My committees'), style: const TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
      ),
      body: Column(
        children: [
          // The day: previous / pick / next
          Padding(
            padding: const EdgeInsets.fromLTRB(8, 8, 8, 0),
            child: Row(
              children: [
                IconButton(
                  key: const ValueKey('day-previous'),
                  tooltip: tr('اليوم السابق', 'Previous day'),
                  icon: const Icon(Icons.chevron_left_rounded),
                  onPressed: () => _moveDay(-1),
                ),
                Expanded(
                  child: TextButton.icon(
                    key: const ValueKey('day-pick'),
                    onPressed: _pickDay,
                    icon: const Icon(Icons.event_rounded),
                    label: Text(
                      _isToday ? '${tr('اليوم', 'Today')} · ${committeeDate(_day)}' : committeeDate(_day),
                      style: const TextStyle(fontWeight: FontWeight.bold),
                    ),
                  ),
                ),
                IconButton(
                  key: const ValueKey('day-next'),
                  tooltip: tr('اليوم التالي', 'Next day'),
                  icon: const Icon(Icons.chevron_right_rounded),
                  onPressed: () => _moveDay(1),
                ),
              ],
            ),
          ),
          Expanded(
            child: committees == null && _error == null
                ? const Center(child: CircularProgressIndicator())
                : RefreshIndicator(
                    onRefresh: _load,
                    child: ListView(
                      physics: const AlwaysScrollableScrollPhysics(),
                      padding: const EdgeInsets.all(16),
                      children: [
                        if (committees == null) ...[
                          const SizedBox(height: 60),
                          Icon(Icons.cloud_off_rounded, size: 48, color: palette.muted),
                          const SizedBox(height: 12),
                          Text(_error!, textAlign: TextAlign.center, style: TextStyle(color: palette.ink)),
                          Center(child: TextButton(onPressed: _load, child: Text(tr('إعادة المحاولة', 'Try again')))),
                        ] else if (committees.isEmpty) ...[
                          const SizedBox(height: 60),
                          Icon(Icons.event_available_rounded, size: 52, color: palette.muted),
                          const SizedBox(height: 12),
                          Text(
                            tr('ليست لديك لجان امتحانات في هذا اليوم', 'You supervise no exam committee on this day'),
                            textAlign: TextAlign.center,
                            style: TextStyle(color: palette.muted),
                          ),
                        ] else
                          for (final c in committees) _card(c),
                      ],
                    ),
                  ),
          ),
        ],
      ),
    );
  }

  Widget _card(MyCommittee c) {
    final palette = context.palette;
    final done = c.studentCount > 0 && c.recordedCount >= c.studentCount;
    return Card(
      key: ValueKey('committee-${c.examId}-${c.committeeId}'),
      elevation: 0,
      color: palette.card,
      margin: const EdgeInsets.only(bottom: 14),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18), side: BorderSide(color: palette.line)),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: () => _open(c),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Wrap(
                spacing: 8,
                runSpacing: 6,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                    decoration: BoxDecoration(color: AppTheme.blue, borderRadius: BorderRadius.circular(12)),
                    child: Text('${tr('لجنة', 'Committee')} ${c.committeeNumber}',
                        style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold)),
                  ),
                  _Pill(c.isHead ? tr('رئيس لجنة', 'Head of committee') : tr('ملاحظ', 'Proctor'), palette.chip, palette.ink),
                  Text('${committeeClock(c.start)} - ${committeeClock(c.end)}',
                      textDirection: TextDirection.ltr, style: TextStyle(color: palette.muted, fontSize: 13)),
                ],
              ),
              const SizedBox(height: 12),
              Text(c.subject, style: TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: palette.ink)),
              Text(committeeExamType(c.examType), style: TextStyle(color: palette.muted)),
              const SizedBox(height: 8),
              Row(
                children: [
                  Icon(Icons.place_rounded, size: 18, color: palette.muted),
                  const SizedBox(width: 4),
                  Expanded(
                    child: Text([c.location, c.schoolName].where((s) => s.isNotEmpty).join(' · '),
                        style: TextStyle(color: palette.ink)),
                  ),
                ],
              ),
              const SizedBox(height: 10),
              Row(
                children: [
                  Icon(done ? Icons.check_circle_rounded : Icons.how_to_reg_rounded,
                      size: 18, color: done ? CommitteeAttendance.present.color : AppTheme.blue),
                  const SizedBox(width: 4),
                  Expanded(
                    child: Text(
                      tr('تم تسجيل حضور ${c.recordedCount} من ${c.studentCount}', 'Attendance recorded: ${c.recordedCount} of ${c.studentCount}'),
                      style: TextStyle(color: palette.ink, fontWeight: FontWeight.w600),
                    ),
                  ),
                  Icon(Icons.chevron_right_rounded, color: palette.muted),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Pill extends StatelessWidget {
  const _Pill(this.text, this.background, this.color);
  final String text;
  final Color background;
  final Color color;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
        decoration: BoxDecoration(color: background, borderRadius: BorderRadius.circular(10)),
        child: Text(text, style: TextStyle(color: color, fontSize: 12, fontWeight: FontWeight.w600)),
      );
}

/// What the teacher has set for a student (saved or not)
class _Row {
  _Row(SheetStudent s)
      : status = s.status,
        checkIn = s.checkIn,
        checkOut = s.checkOut,
        notes = s.notes;

  CommitteeAttendance? status;
  int? checkIn;
  int? checkOut;
  String notes;

  bool differsFrom(SheetStudent s) =>
      status != s.status || checkIn != s.checkIn || checkOut != s.checkOut || notes.trim() != s.notes.trim();
}

/// A committee's attendance for one exam: status, check-in / check-out and notes for each student
class CommitteeSheetScreen extends StatefulWidget {
  const CommitteeSheetScreen({
    super.key,
    required this.examId,
    required this.committeeId,
    required this.title,
    this.api = const CommitteeApi(),
    this.onSessionExpired,
  });

  final String examId;
  final String committeeId;
  final String title;
  final CommitteeApi api;
  final VoidCallback? onSessionExpired;

  @override
  State<CommitteeSheetScreen> createState() => _CommitteeSheetScreenState();
}

class _CommitteeSheetScreenState extends State<CommitteeSheetScreen> {
  CommitteeSheet? _sheet;
  final Map<String, _Row> _rows = {};
  String? _error;
  bool _saving = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() => _error = null);
    try {
      final sheet = await widget.api.sheet(widget.examId, widget.committeeId);
      if (!mounted) return;
      setState(() {
        _sheet = sheet;
        _rows
          ..clear()
          ..addEntries(sheet.students.map((s) => MapEntry(s.studentId, _Row(s))));
      });
    } on CommitteeException catch (e) {
      if (!mounted) return;
      if (e.sessionExpired && widget.onSessionExpired != null) {
        widget.onSessionExpired!();
        return;
      }
      setState(() => _error = e.message);
    }
  }

  /// Students with a status whose row differs from what is saved
  List<SheetStudent> get _changed => [
        for (final s in _sheet?.students ?? const <SheetStudent>[])
          if (_rows[s.studentId]!.status != null && _rows[s.studentId]!.differsFrom(s)) s,
      ];

  int get _now {
    final now = widget.api.clock;
    return now.hour * 60 + now.minute;
  }

  void _setStatus(String studentId, CommitteeAttendance status) {
    setState(() {
      final row = _rows[studentId]!;
      row.status = status;
      if (status.isAway) {
        row.checkIn = null;
        row.checkOut = null;
      } else {
        row.checkIn ??= _now;
      }
    });
  }

  void _allPresent() {
    final now = _now;
    setState(() {
      for (final row in _rows.values) {
        if (row.status != null) continue;
        row.status = CommitteeAttendance.present;
        row.checkIn = now;
      }
    });
  }

  void _allOut() {
    final now = _now;
    setState(() {
      for (final row in _rows.values) {
        if (row.status == null || row.status!.isAway || row.checkIn == null || row.checkOut != null) continue;
        if (now > row.checkIn!) row.checkOut = now;
      }
    });
  }

  Future<void> _pickTime(String studentId, {required bool checkOut}) async {
    final row = _rows[studentId]!;
    final current = (checkOut ? row.checkOut : row.checkIn) ?? _now;
    final picked = await showTimePicker(context: context, initialTime: TimeOfDay(hour: current ~/ 60, minute: current % 60));
    if (picked == null || !mounted) return;
    setState(() {
      final minutes = picked.hour * 60 + picked.minute;
      if (checkOut) {
        row.checkOut = minutes;
      } else {
        row.checkIn = minutes;
      }
    });
  }

  Future<void> _editNotes(SheetStudent student) async {
    final row = _rows[student.studentId]!;
    final notes = await showDialog<String>(
      context: context,
      builder: (_) => _NotesDialog(title: student.name.isEmpty ? tr('ملاحظات', 'Notes') : student.name, notes: row.notes),
    );
    if (notes != null && mounted) setState(() => row.notes = notes);
  }

  void _show(String message) {
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(SnackBar(content: Text(message)));
  }

  Future<void> _save() async {
    final changed = _changed;
    if (changed.isEmpty || _saving) return;
    // The same checks as the server, so the teacher sees which student
    for (final s in changed) {
      final row = _rows[s.studentId]!;
      if (row.checkOut != null && row.checkIn == null) {
        return _show('${_label(s)}: ${CommitteeService.errorText('CheckInRequired')}');
      }
      if (row.checkOut != null && row.checkOut! <= row.checkIn!) {
        return _show('${_label(s)}: ${CommitteeService.errorText('CheckOutBeforeCheckIn')}');
      }
    }
    setState(() => _saving = true);
    try {
      await widget.api.saveAttendance(widget.examId, widget.committeeId, [
        for (final s in changed)
          AttendanceEntry(
            studentId: s.studentId,
            status: _rows[s.studentId]!.status!,
            checkIn: _rows[s.studentId]!.checkIn,
            checkOut: _rows[s.studentId]!.checkOut,
            notes: _rows[s.studentId]!.notes,
          ),
      ]);
      if (!mounted) return;
      _show(tr('تم حفظ الحضور', 'The attendance was saved'));
      await _load();
    } on CommitteeException catch (e) {
      if (!mounted) return;
      if (e.sessionExpired && widget.onSessionExpired != null) {
        widget.onSessionExpired!();
        return;
      }
      _show(e.message);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  String _label(SheetStudent s) => s.name.isNotEmpty ? s.name : '${tr('رقم الجلوس', 'Seat')} ${s.seatNumber ?? '-'}';

  Future<bool> _confirmLeave() async {
    final leave = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: Text(tr('تغييرات غير محفوظة', 'Unsaved changes')),
        content: Text(tr('لم يتم حفظ الحضور. الخروج بدون حفظ؟', 'The attendance is not saved. Leave without saving?')),
        actions: [
          TextButton(onPressed: () => Navigator.of(dialogContext).pop(false), child: Text(tr('البقاء', 'Stay'))),
          TextButton(onPressed: () => Navigator.of(dialogContext).pop(true), child: Text(tr('خروج', 'Leave'))),
        ],
      ),
    );
    return leave == true;
  }

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    final sheet = _sheet;
    final changed = _changed.length;
    return PopScope(
      canPop: changed == 0,
      onPopInvokedWithResult: (didPop, _) async {
        if (didPop) return;
        if (await _confirmLeave() && context.mounted) Navigator.of(context).pop();
      },
      child: Scaffold(
        appBar: AppBar(
          title: Text(
            sheet == null ? tr('كشف الحضور', 'Attendance sheet') : '${tr('لجنة', 'Committee')} ${sheet.committeeNumber}',
            style: const TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
          ),
        ),
        floatingActionButton: sheet == null || changed == 0
            ? null
            : FloatingActionButton.extended(
                key: const ValueKey('save-attendance'),
                onPressed: _saving ? null : _save,
                icon: _saving
                    ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                    : const Icon(Icons.save_rounded),
                label: Text('${tr('حفظ', 'Save')} ($changed)'),
              ),
        body: sheet == null
            ? (_error == null
                ? const Center(child: CircularProgressIndicator())
                : ListView(
                    padding: const EdgeInsets.all(16),
                    children: [
                      const SizedBox(height: 60),
                      Icon(Icons.cloud_off_rounded, size: 48, color: palette.muted),
                      const SizedBox(height: 12),
                      Text(_error!, textAlign: TextAlign.center, style: TextStyle(color: palette.ink)),
                      Center(child: TextButton(onPressed: _load, child: Text(tr('إعادة المحاولة', 'Try again')))),
                    ],
                  ))
            : RefreshIndicator(
                onRefresh: _load,
                child: ListView(
                  physics: const AlwaysScrollableScrollPhysics(),
                  padding: const EdgeInsets.fromLTRB(16, 12, 16, 96),
                  children: [
                    _header(sheet),
                    if (sheet.namesUnavailable)
                      Padding(
                        padding: const EdgeInsets.only(bottom: 10),
                        child: Text(tr('تعذر تحميل أسماء الطلاب، تظهر أرقام الجلوس فقط.', 'The names could not be loaded; seat numbers are shown.'),
                            style: const TextStyle(color: Color(0xFFD08A00))),
                      ),
                    _counts(),
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 8,
                      children: [
                        OutlinedButton.icon(
                          key: const ValueKey('all-present'),
                          onPressed: _allPresent,
                          icon: const Icon(Icons.done_all_rounded, size: 18),
                          label: Text(tr('حضور الباقين الآن', 'Rest present now')),
                        ),
                        OutlinedButton.icon(
                          key: const ValueKey('all-out'),
                          onPressed: _allOut,
                          icon: const Icon(Icons.logout_rounded, size: 18),
                          label: Text(tr('انصراف الآن', 'Check-out now')),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    if (sheet.students.isEmpty)
                      Padding(
                        padding: const EdgeInsets.only(top: 40),
                        child: Text(tr('لا يوجد طلاب في هذه اللجنة', 'No students in this committee'),
                            textAlign: TextAlign.center, style: TextStyle(color: palette.muted)),
                      ),
                    for (final s in sheet.students) _studentCard(s),
                  ],
                ),
              ),
      ),
    );
  }

  Widget _header(CommitteeSheet sheet) {
    final palette = context.palette;
    return Card(
      elevation: 0,
      color: palette.card,
      margin: const EdgeInsets.only(bottom: 12),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18), side: BorderSide(color: palette.line)),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(widget.title, style: TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: palette.ink)),
            Text('${committeeExamType(sheet.examType)} · ${sheet.examDate} · ${committeeClock(sheet.start)} - ${committeeClock(sheet.end)}',
                style: TextStyle(color: palette.muted)),
            const SizedBox(height: 6),
            Text([sheet.location, sheet.schoolName].where((s) => s.isNotEmpty).join(' · '), style: TextStyle(color: palette.ink)),
            if (sheet.proctors.isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text('${tr('الملاحظون', 'Proctors')}: ${sheet.proctors.join('، ')}', style: TextStyle(color: palette.muted, fontSize: 13)),
              ),
          ],
        ),
      ),
    );
  }

  Widget _counts() {
    final rows = _rows.values;
    return Wrap(
      spacing: 6,
      runSpacing: 6,
      children: [
        for (final s in CommitteeAttendance.values)
          _Pill('${s.label}: ${rows.where((r) => r.status == s).length}', s.color.withValues(alpha: 0.14), s.color),
        _Pill('${tr('لم يُسجل', 'Not recorded')}: ${rows.where((r) => r.status == null).length}', context.palette.chip, context.palette.ink),
      ],
    );
  }

  Widget _studentCard(SheetStudent s) {
    final palette = context.palette;
    final row = _rows[s.studentId]!;
    final away = row.status?.isAway ?? true;
    return Card(
      key: ValueKey('student-${s.studentId}'),
      elevation: 0,
      color: palette.card,
      margin: const EdgeInsets.only(bottom: 10),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: row.differsFrom(s) ? AppTheme.blue : palette.line),
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(12, 10, 12, 8),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Container(
                  constraints: const BoxConstraints(minWidth: 52),
                  padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                  decoration: BoxDecoration(color: palette.chip, borderRadius: BorderRadius.circular(8)),
                  child: Text('${s.seatNumber ?? '—'}',
                      textAlign: TextAlign.center, style: TextStyle(fontWeight: FontWeight.bold, color: palette.ink)),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: Text(s.name.isEmpty ? '—' : s.name,
                      style: TextStyle(fontWeight: FontWeight.w600, color: palette.ink)),
                ),
                IconButton(
                  key: ValueKey('notes-${s.studentId}'),
                  tooltip: tr('ملاحظات', 'Notes'),
                  visualDensity: VisualDensity.compact,
                  icon: Icon(row.notes.trim().isEmpty ? Icons.sticky_note_2_outlined : Icons.sticky_note_2_rounded,
                      color: row.notes.trim().isEmpty ? palette.muted : AppTheme.blue),
                  onPressed: () => _editNotes(s),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Wrap(
              spacing: 6,
              runSpacing: 6,
              children: [
                for (final status in CommitteeAttendance.values)
                  ChoiceChip(
                    key: ValueKey('status-${s.studentId}-${status.name}'),
                    label: Text(status.label),
                    selected: row.status == status,
                    selectedColor: status.color.withValues(alpha: 0.2),
                    labelStyle: TextStyle(color: row.status == status ? status.color : palette.ink, fontWeight: FontWeight.w600),
                    onSelected: (_) => _setStatus(s.studentId, status),
                  ),
              ],
            ),
            if (!away)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Row(
                  children: [
                    Expanded(child: _timeButton(s, checkOut: false, value: row.checkIn)),
                    const SizedBox(width: 8),
                    Expanded(child: _timeButton(s, checkOut: true, value: row.checkOut)),
                  ],
                ),
              ),
            if (row.notes.trim().isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(row.notes.trim(), style: TextStyle(color: palette.muted, fontSize: 13)),
              ),
          ],
        ),
      ),
    );
  }

  Widget _timeButton(SheetStudent s, {required bool checkOut, required int? value}) {
    final label = checkOut ? tr('الانصراف', 'Check-out') : tr('الحضور', 'Check-in');
    return OutlinedButton.icon(
      key: ValueKey('${checkOut ? 'out' : 'in'}-${s.studentId}'),
      onPressed: () => _pickTime(s.studentId, checkOut: checkOut),
      icon: Icon(checkOut ? Icons.logout_rounded : Icons.login_rounded, size: 18),
      label: Text(value == null ? label : '$label ${committeeClock(value)}'),
    );
  }
}

/// Notes for a student; owns its text controller (disposed after the dialog has closed)
class _NotesDialog extends StatefulWidget {
  const _NotesDialog({required this.title, required this.notes});
  final String title;
  final String notes;

  @override
  State<_NotesDialog> createState() => _NotesDialogState();
}

class _NotesDialogState extends State<_NotesDialog> {
  late final _controller = TextEditingController(text: widget.notes);

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
        title: Text(widget.title),
        content: TextField(
          key: const ValueKey('notes-field'),
          controller: _controller,
          maxLength: 500,
          maxLines: 3,
          autofocus: true,
          decoration: InputDecoration(hintText: tr('ملاحظات', 'Notes')),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(), child: Text(tr('إلغاء', 'Cancel'))),
          FilledButton(onPressed: () => Navigator.of(context).pop(_controller.text), child: Text(tr('تم', 'Done'))),
        ],
      );
}
