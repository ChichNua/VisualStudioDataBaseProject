using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CursedWork
{
    public partial class Form1 : Form
    {
        //ссылки на sql-функции для CRUD
        private OperationWitchStudent instructionsStudent = new OperationWitchStudent();
        private OperationWitchTeacher instructionsTeacher = new OperationWitchTeacher();
        private OperationWitchGroup   instructionsGroup   = new OperationWitchGroup();
        private OperationWitchSubject instructionsSubject = new OperationWitchSubject();
        private OperationWitchJournal instructionsJournal = new OperationWitchJournal();
        private OperationWitchExams   instructionsExams   = new OperationWitchExams();
        private OperationWitchMarks   instructionsMarks   = new OperationWitchMarks();
        

        //Функциональные глобальные переменные
        public string table_update_groupID   = "";
        public int    table_update_journalID = 0;
        public int    table_update_examsID   = 0;
        public int    table_update_marksID   = 0;


        public Form1()
        {
            InitializeComponent();
        }
        
        private void Form1_Load(object sender, EventArgs e)
        {
            //Задание максимальных занчений textbox-полей для заполнения данных
            StudentLastName.MaxLength   = 50;
            StudentName.MaxLength       = 50;
            StudentPatronymic.MaxLength = 50;
            StudentPhone.MaxLength      = 11;
            TeacherLastName.MaxLength   = 50;
            TeacherName.MaxLength       = 50;
            TeacherPatronymic.MaxLength = 50;
            TeacherPhone.MaxLength      = 11;
            GroupLabel.MaxLength        = 50;
            SubjectLabel.MaxLength      = 50;
            ExamLabel.MaxLength         = 50;
            //Загрузка данных в comboBox из DB
            instructionsGroup.GetTableGroup(GroupsSelection);
            instructionsGroup.GetTableGroup(GroupSelectionForSubject);
            instructionsTeacher.GetTableTeacher(TeacherSelectionForSubject);
            instructionsGroup.GetTableGroup(ChangeGroupSelection);
            instructionsGroup.GetTableGroup(JournalGroupComboBox);
            instructionsGroup.GetTableGroup(ExamsGroupComboBox);
            //Установка переключателей по группам в журнале и экзамене
            JournalGroupComboBox.SelectedIndexChanged += JournalGroupComboBox_SelectedIndexChanged;
            ExamsGroupComboBox.SelectedIndexChanged += ExamsGroupComboBox_SelectedIndexChanged;
            //Фиксированные границы окна программы
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
        }

        // Буффер подгрузки изображений для students/teachers
        public static Image ToImage(byte[] data)
        {
            if (data == null)
            {
                return null;
            }
            Image img;
            using (MemoryStream stream = new MemoryStream(data))
            {
                using (Image temp = Image.FromStream(stream))
                {
                    img = new Bitmap(temp);
                }
            }
            return img;
        }

        //
        // Students
        //
        private void buttonFillStudent_Click(object sender, EventArgs e)
        {
            instructionsStudent.FillTableStudent(TableForStudent);
            TableForStudent.Columns[2].HeaderText = "Имя";
            TableForStudent.Columns[3].HeaderText = "Фамилия";
            TableForStudent.Columns[4].HeaderText = "Отчетство";
            TableForStudent.Columns[5].HeaderText = "Год рождения";
            TableForStudent.Columns[6].HeaderText = "Класс";
            TableForStudent.Columns[7].HeaderText = "Номер телефона";
            foreach (DataGridViewColumn column in TableForStudent.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            panelAddStudent.Enabled = true;
            DeleteStudent.Enabled = true;
            CreateStudentButton.Enabled = true;
        }

        private void TableForStudent_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForStudent.Rows.Count)
                return;

            try
            {
                if (SQLConnect.Connections == null)
                {
                    SQLConnect.Connect();
                }

                SQLConnect.Connections.Open();

                // Считываем из таблицы ID
                string id = TableForStudent.CurrentRow.Cells[0].Value.ToString();

                FbCommand cmd1 = new FbCommand("select PHOTO from STUDENTS where ID = " + id, SQLConnect.Connections);
                FbDataReader reader = cmd1.ExecuteReader();
                if (reader.Read())
                {
                    byte[] byteBLOBData = (byte[])reader["PHOTO"];
                    pictureBoxStudent.Image = ToImage(byteBLOBData);
                }
                SQLConnect.Connections.Close();
            }
            catch (Exception) {
                MessageBox.Show("вне индекса");
                SQLConnect.Connections.Close();
            }
        }

        private void CreateStudentButton_Click(object sender, EventArgs e)
        {
            if (StudentLastName.Text != "" && StudentName.Text != "" && StudentPatronymic.Text != "" && StudentPhone.Text.Length == 11 && openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    if (StudentPhone.Text[0] == '8' && StudentPhone.Text[1] == '9')
                    {
                        instructionsStudent.UploadInStudent(StudentName.Text, StudentLastName.Text, StudentPatronymic.Text, StudentBirthday.Value, GroupsSelection, StudentPhone.Text, openFileDialog1);
                        instructionsStudent.FillTableStudent(TableForStudent);
                        StudentLastName.Text = "";
                        StudentName.Text = "";
                        StudentPatronymic.Text = "";
                        StudentPhone.Text = "";
                        MessageBox.Show("Ученик успешно добавлен");
                    }
                    else
                    {
                        MessageBox.Show("Номер должен начинаться с 89... !");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Проверьте ввод данных\n{ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Не все данные введены");
            }
        }

        private void DeleteStudent_Click(object sender, EventArgs e)
        {
            buttonFillStudent.Enabled = false;
            DeleteStudent.Enabled = false;
            CreateStudentButton.Enabled = false;
            panelAddStudent.Enabled = false;
            buttonDelCancelStudent.Enabled = true;
            TableForStudent.CellMouseClick += TableForStudent_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForStudent_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            // Проверка: клик не по заголовку и в пределах данных
            if (e.RowIndex < 0 || e.RowIndex >= TableForStudent.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForStudent.Rows[e.RowIndex];
            // Предполагается, что ID — это первая колонка (индекс 0)
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int studentId))
            {
                MessageBox.Show("Не удалось определить ID студента.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить этого студента?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Удаление из БД
                instructionsStudent.DeleteStudentData(studentId);
                instructionsStudent.FillTableStudent(TableForStudent);

                MessageBox.Show("Студент успешно удалён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении студента:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonFillStudent.Enabled = true;
                DeleteStudent.Enabled = true;
                CreateStudentButton.Enabled = true;
                panelAddStudent.Enabled = true;
                buttonDelCancelStudent.Enabled = false;
                TableForStudent.CellMouseClick -= TableForStudent_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }
            
        }

        private void buttonDelCancelStudent_Click(object sender, EventArgs e)
        {
            buttonFillStudent.Enabled = true;
            DeleteStudent.Enabled = true;
            CreateStudentButton.Enabled = true;
            panelAddStudent.Enabled = true;
            buttonDelCancelStudent.Enabled = false;
            TableForStudent.CellMouseClick -= TableForStudent_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;
        }

        //
        // Teachers
        //
        private void buttonFillTeacher_Click(object sender, EventArgs e)
        {
            instructionsTeacher.FillTableTeacher(TableForTeacher);
            TableForTeacher.Columns[2].HeaderText = "Имя";
            TableForTeacher.Columns[3].HeaderText = "Фамилия";
            TableForTeacher.Columns[4].HeaderText = "Отчетство";
            TableForTeacher.Columns[5].HeaderText = "Специализация";
            TableForTeacher.Columns[6].HeaderText = "Номер телефона";
            foreach (DataGridViewColumn column in TableForTeacher.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            panelAddTeacher.Enabled = true;
            DeleteTeacher.Enabled = true;
            CreateTeacherButton.Enabled = true;
        }

        private void TableForTeacher_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForTeacher.Rows.Count)
                return;

            try
            {

                if (SQLConnect.Connections == null)
                {
                    SQLConnect.Connect();
                }

                SQLConnect.Connections.Open();

                // Считываем из таблицы ID
                string id = TableForTeacher.CurrentRow.Cells[0].Value.ToString();

                FbCommand cmd1 = new FbCommand("select PHOTO from TEACHERS where ID = " + id, SQLConnect.Connections);
                FbDataReader reader = cmd1.ExecuteReader();
                if (reader.Read())
                {
                    byte[] byteBLOBData = (byte[])reader["PHOTO"];
                    pictureBoxTeacher.Image = ToImage(byteBLOBData);
                }
                SQLConnect.Connections.Close();
            }
            catch (Exception)
            {
                MessageBox.Show("вне индекса");
                SQLConnect.Connections.Close();
            }
        }

        private void CreateTeacherButton_Click(object sender, EventArgs e)
        {
            if (TeacherLastName.Text != "" && TeacherName.Text != "" && TeacherPatronymic.Text != "" && TeacherPhone.Text.Length == 11 && openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    if (TeacherPhone.Text[0] == '8' && TeacherPhone.Text[1] == '9')
                    {
                        instructionsTeacher.UploadInTeacher(TeacherName.Text, TeacherLastName.Text, TeacherPatronymic.Text, SpecializationSelection, TeacherPhone.Text, openFileDialog1);
                        instructionsTeacher.FillTableTeacher(TableForTeacher);
                        instructionsTeacher.GetTableTeacher(TeacherSelectionForSubject);
                        TeacherLastName.Text = "";
                        TeacherName.Text = "";
                        TeacherPatronymic.Text = "";
                        TeacherPhone.Text = "";
                        MessageBox.Show("Учитель успешно добавлен");
                    }
                    else
                    {
                        MessageBox.Show("Номер должен начинаться с 89... !");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Проверьте ввод данных\n{ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Не все данные введены");
            }
        }

        private void DeleteTeacher_Click(object sender, EventArgs e)
        {
            buttonFillTeacher.Enabled = false;
            DeleteTeacher.Enabled = false;
            CreateTeacherButton.Enabled = false;
            panelAddTeacher.Enabled = false;
            buttonDelCancelTeacher.Enabled = true;
            TableForTeacher.CellMouseClick += TableForTeacher_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForTeacher_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            // Проверка: клик не по заголовку и в пределах данных
            if (e.RowIndex < 0 || e.RowIndex >= TableForTeacher.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForTeacher.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int teacherId))
            {
                MessageBox.Show("Не удалось определить ID учителя.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить этого учителя?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Удаление из БД
                instructionsTeacher.DeleteTeacherData(teacherId);
                instructionsTeacher.FillTableTeacher(TableForTeacher);
                instructionsTeacher.GetTableTeacher(TeacherSelectionForSubject);

                MessageBox.Show("Учитель успешно удалён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении учителя:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonFillTeacher.Enabled = true;
                DeleteTeacher.Enabled = true;
                CreateTeacherButton.Enabled = true;
                panelAddTeacher.Enabled = true;
                buttonDelCancelTeacher.Enabled = false;
                TableForTeacher.CellMouseClick -= TableForTeacher_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }

        }

        private void buttonDelCancelTeacher_Click(object sender, EventArgs e)
        {
            buttonFillTeacher.Enabled = true;
            DeleteTeacher.Enabled = true;
            CreateTeacherButton.Enabled = true;
            panelAddTeacher.Enabled = true;
            buttonDelCancelTeacher.Enabled = false;
            TableForTeacher.CellMouseClick -= TableForTeacher_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;
        }

        //
        // Groups
        //
        private void buttonFillGroup_Click(object sender, EventArgs e)
        {
            instructionsGroup.FillTableGroup(TableForGroup);
            TableForGroup.Columns[1].HeaderText = "Группа";
            foreach (DataGridViewColumn column in TableForGroup.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            DeleteGroup.Enabled = true;
            CreateGroupButton.Enabled = true;
            GroupLabel.Enabled = true;
            ChangeStudentGroupButton.Enabled = true;
        }

        private void CreateGroupButton_Click(object sender, EventArgs e)
        {
            if (GroupLabel.Text != "")
            {
                instructionsGroup.UploadInGroup(GroupLabel.Text);
                instructionsGroup.FillTableGroup(TableForGroup);

                instructionsGroup.GetTableGroup(GroupsSelection);
                instructionsGroup.GetTableGroup(GroupSelectionForSubject);
                instructionsGroup.GetTableGroup(ChangeGroupSelection);
                instructionsGroup.GetTableGroup(JournalGroupComboBox);
                GroupLabel.Text = "";
                MessageBox.Show("Группа успешно добавлена");
            } 
            else
            {
                MessageBox.Show("Не все данные введены");
            }

        }

        private void TableForGroup_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForGroup.Rows.Count)
                return;

            try
            {
                if (SQLConnect.Connections == null)
                {
                    SQLConnect.Connect();
                }

                string id = TableForGroup.CurrentRow.Cells[0].Value.ToString();

                instructionsGroup.GetStudentsFromGroupID(TableStudentsFromGroup, id);
                TableStudentsFromGroup.Columns[1].HeaderText = "Фамилия";
                TableStudentsFromGroup.Columns[2].HeaderText = "Имя";
                TableStudentsFromGroup.Columns[3].HeaderText = "Отчетство";

                table_update_groupID = id;

                SQLConnect.Connections.Close();
            }
            catch (Exception)
            {
                MessageBox.Show("вне индекса");
                SQLConnect.Connections.Close();
            }
        }

        private void DeleteGroup_Click(object sender, EventArgs e)
        {
            buttonFillGroup.Enabled = false;
            DeleteGroup.Enabled = false;
            CreateGroupButton.Enabled = false;
            GroupLabel.Enabled = false;
            buttonDelCancelGroup.Enabled = true;

            TableStudentsFromGroup.Enabled = false;
            ChangeStudentGroupButton.Enabled = false;

            TableForGroup.CellMouseClick += TableForGroup_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForGroup_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForGroup.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForGroup.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int groupId))
            {
                MessageBox.Show("Не удалось определить ID группы.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить эту группу?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Проверка, есть ли ученики в этой группе
                if (instructionsGroup.IsGroupInUse(groupId))
                {
                    MessageBox.Show(
                        "Невозможно удалить группу: в ней числятся ученики.\n" +
                        "Сначала переведите или удалите всех учеников из этой группы.",
                        "Удаление запрещено",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }

                // Удаление из БД
                instructionsGroup.DeleteGroupData(groupId);
                instructionsGroup.FillTableGroup(TableForGroup);

                instructionsGroup.GetTableGroup(GroupsSelection);
                instructionsGroup.GetTableGroup(GroupSelectionForSubject);
                instructionsGroup.GetTableGroup(ChangeGroupSelection);
                instructionsGroup.GetTableGroup(JournalGroupComboBox);

                MessageBox.Show("Группа успешно удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении группы:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonFillGroup.Enabled = true;
                DeleteGroup.Enabled = true;
                CreateGroupButton.Enabled = true;
                GroupLabel.Enabled = true;
                TableStudentsFromGroup.Enabled = true;
                buttonDelCancelGroup.Enabled = false;

                TableStudentsFromGroup.Enabled = true;
                ChangeStudentGroupButton.Enabled = true;

                TableForGroup.CellMouseClick -= TableForGroup_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }

        }

        private void buttonDelCancelGroup_Click(object sender, EventArgs e)
        {
            buttonFillGroup.Enabled = true;
            DeleteGroup.Enabled = true;
            CreateGroupButton.Enabled = true;
            GroupLabel.Enabled = true;
            buttonDelCancelGroup.Enabled = false;

            TableStudentsFromGroup.Enabled = true;
            ChangeStudentGroupButton.Enabled = true;

            TableForGroup.CellMouseClick -= TableForGroup_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;
        }

        private void ChangeStudentGroupButton_Click(object sender, EventArgs e)
        {
            try
            {
                buttonFillGroup.Enabled = false;
                DeleteGroup.Enabled = false;
                CreateGroupButton.Enabled = false;
                GroupLabel.Enabled = false;
                buttonDelCancelGroup.Enabled = false;

                panel3.Visible = true;
                TableStudentsFromGroup.BackgroundColor = Color.FromArgb(255, 100, 100); 

                TableStudentsFromGroup.CellMouseClick += ChangeStudentGroup_MouseClick;
                GuideMessageLabel.Text = "Выберите группу и нажмите на ученика в таблице";
                GuideMessageLabel.Visible = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Что-то пошло не так!\n{ex.Message}");
            }
        }


        private void ChangeStudentGroup_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            // Проверка: клик не по заголовку и в пределах данных
            if (e.RowIndex < 0 || e.RowIndex >= TableStudentsFromGroup.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableStudentsFromGroup.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int studentId))
            {
                MessageBox.Show("Не удалось определить ID студента.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите сменить группу этого студента?",
                "Подтверждение смены?",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
            {
                buttonFillGroup.Enabled = true;
                DeleteGroup.Enabled = true;
                CreateGroupButton.Enabled = true;
                GroupLabel.Enabled = true;

                panel3.Visible = false;
                TableStudentsFromGroup.BackgroundColor = SystemColors.AppWorkspace;

                TableStudentsFromGroup.CellMouseClick -= ChangeStudentGroup_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
                return;
            }

            if (ChangeGroupSelection.SelectedValue == null ||
                ChangeGroupSelection.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Не выбрана группа для перевода.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int newGroupId = Convert.ToInt32(ChangeGroupSelection.SelectedValue);

            try
            {
                // Смена группы через sql-запрос
                instructionsGroup.ChangeGroupOfStudent(studentId, newGroupId);

                MessageBox.Show("Группа студента изменена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при смене группы:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonFillGroup.Enabled = true;
                DeleteGroup.Enabled = true;
                CreateGroupButton.Enabled = true;
                GroupLabel.Enabled = true;

                panel3.Visible = false;
                TableStudentsFromGroup.BackgroundColor = SystemColors.AppWorkspace;

                instructionsGroup.GetStudentsFromGroupID(TableStudentsFromGroup, table_update_groupID);
                if (table_update_journalID > 0)
                {
                    instructionsJournal.FillTableJournal(TableForJournal, table_update_journalID);
                    instructionsStudent.FillTableStudent(TableForStudent);
                    instructionsSubject.GetSubjectForJournal(SubjectSelectionForJournal, table_update_journalID);
                    instructionsStudent.GetStudentForJournal(StudentSelectionForJournal, table_update_journalID);
                }

                TableStudentsFromGroup.CellMouseClick -= ChangeStudentGroup_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }

        }

        //
        // Subjects
        //
        private void buttonFillSubject_Click(object sender, EventArgs e)
        {
            instructionsSubject.FillTableSubject(TableForSubject);
            TableForSubject.Columns[1].HeaderText = "Группа";
            TableForSubject.Columns[2].HeaderText = "ФИО преподавателя";
            TableForSubject.Columns[3].HeaderText = "Занятие";
            foreach (DataGridViewColumn column in TableForSubject.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            panelAddSubject.Enabled = true;
            DeleteSubject.Enabled = true;
            CreateSubjectButton.Enabled = true;
            SubjectLabel.Enabled = true;
        }

        private void CreateSubjectButton_Click(object sender, EventArgs e)
        {
            if (SubjectLabel.Text != "")
            {
                try
                {
                    instructionsSubject.UploadInSubject(GroupSelectionForSubject, TeacherSelectionForSubject, SubjectLabel.Text);
                    instructionsSubject.FillTableSubject(TableForSubject);
                    SubjectLabel.Text = "";
                    MessageBox.Show("Дисциплина успешно добавлена");
                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Проверьте ввод данных\n{ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Не все данные введены");
            }
        }

        private void DeleteSubject_Click(object sender, EventArgs e)
        {
            buttonFillSubject.Enabled = false;
            DeleteSubject.Enabled = false;
            CreateSubjectButton.Enabled = false;
            SubjectLabel.Enabled = false;
            panelAddSubject.Enabled = false;
            buttonDelCancelSubject.Enabled = true;
            TableForSubject.CellMouseClick += TableForSubject_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForSubject_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForSubject.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForSubject.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int subjectId))
            {
                MessageBox.Show("Не удалось определить ID дисциплины.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить дисциплину?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Удаление из БД
                instructionsSubject.DeleteSubjectData(subjectId);
                instructionsSubject.FillTableSubject(TableForSubject);

                MessageBox.Show("Дисциплина успешно удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении дисциплины:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonFillSubject.Enabled = true;
                DeleteSubject.Enabled = true;
                CreateSubjectButton.Enabled = true;
                panelAddSubject.Enabled = true;
                TableForSubject.CellMouseClick -= TableForSubject_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }

        }

        private void buttonDelCancelSubject_Click(object sender, EventArgs e)
        {
            buttonFillSubject.Enabled = true;
            DeleteSubject.Enabled = true;
            CreateSubjectButton.Enabled = true;
            SubjectLabel.Enabled = true;
            panelAddSubject.Enabled = true;
            buttonDelCancelSubject.Enabled = false;
            TableForSubject.CellMouseClick -= TableForSubject_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;
        }

        //
        // Journal
        //
        private void JournalGroupComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Проверяем, что выбрано корректное значение
            if (JournalGroupComboBox.SelectedValue == null)
                return;

            // Получаем ID выбранной группы
            object selectedValue = JournalGroupComboBox.SelectedValue;
            if (selectedValue == DBNull.Value)
                return;

            int groupId = Convert.ToInt32(selectedValue);
            table_update_journalID = groupId;

            instructionsJournal.FillTableJournal(TableForJournal, groupId);
            TableForJournal.Columns[1].HeaderText = "ФИО ученика";
            TableForJournal.Columns[2].HeaderText = "Дисциплина";
            TableForJournal.Columns[3].HeaderText = "ФИО преподавателя";
            TableForJournal.Columns[4].HeaderText = "Дата";
            TableForJournal.Columns[5].HeaderText = "Отсутствие";

            instructionsSubject.GetSubjectForJournal(SubjectSelectionForJournal, groupId);
            instructionsStudent.GetStudentForJournal(StudentSelectionForJournal, groupId);

            panelAddJournal.Enabled = true;
            CreateJournalButton.Enabled = true;
            DeleteJournal.Enabled = true;
        }

        private void CreateJournalButton_Click(object sender, EventArgs e)
        {
            try
            {
                instructionsJournal.UploadInJournal(SubjectSelectionForJournal, StudentSelectionForJournal, DateOfJournal, AbsenceCheckBox);
                instructionsJournal.FillTableJournal(TableForJournal, table_update_journalID);
                AbsenceCheckBox.Checked = false;
                MessageBox.Show("Запись в журнале добавлена");

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Проверьте ввод данных\n{ex.Message}");
            }
        }

        private void DeleteJournal_Click(object sender, EventArgs e)
        {
            DeleteJournal.Enabled = false;
            CreateJournalButton.Enabled = false;
            panelAddJournal.Enabled = false;
            buttonDelCancelJournal.Enabled = true;
            TableForJournal.CellMouseClick += TableForJournal_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForJournal_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForJournal.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForJournal.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int journalId))
            {
                MessageBox.Show("Не удалось определить ID журнальной строки.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить журнальную строку?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Удаление из БД
                instructionsJournal.DeleteJournalData(journalId);
                instructionsJournal.FillTableJournal(TableForJournal, table_update_journalID);

                MessageBox.Show("Строка успешно удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении строки:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                DeleteJournal.Enabled = true;
                CreateJournalButton.Enabled = true;
                panelAddJournal.Enabled = true;
                buttonDelCancelJournal.Enabled = false;
                TableForJournal.CellMouseClick -= TableForJournal_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }

        }

        private void buttonDelCancelJournal_Click(object sender, EventArgs e)
        {
            DeleteJournal.Enabled = true;
            CreateJournalButton.Enabled = true;
            panelAddJournal.Enabled = true;
            buttonDelCancelJournal.Enabled = false;
            TableForJournal.CellMouseClick -= TableForJournal_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;
        }

        //
        // Exams
        //
        private void ExamsGroupComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ExamsGroupComboBox.SelectedValue == null)
                return;

            object selectedValue = ExamsGroupComboBox.SelectedValue;
            if (selectedValue == DBNull.Value)
                return;

            // отчистка содержимого таблицы с оценками при смене группы
            TableForMarks.DataSource = null;

            int groupId = Convert.ToInt32(selectedValue);
            table_update_examsID = groupId;

            instructionsExams.FillTableExams(TableForExams, groupId);
            TableForExams.Columns[3].HeaderText = "Дисциплина";
            TableForExams.Columns[4].HeaderText = "Тема";
            TableForExams.Columns[5].HeaderText = "Дата";

            instructionsSubject.GetSubjectForJournal(SubjectSelectionForExams, groupId);
            instructionsStudent.GetStudentForJournal(StudentSelectionForMark, groupId);

            panelAddExam.Enabled = true;
            CreateExamButton.Enabled = true;
            DeleteExam.Enabled = true;

            panelAddMark.Enabled = false;
            CreateMarkButton.Enabled = false;
            DeleteMark.Enabled = false;
            buttonDelCancelMark.Enabled = false;
        }

        private void TableForExams_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForExams.Rows.Count)
                return;

            try
            {
                if (SQLConnect.Connections == null)
                {
                    SQLConnect.Connect();
                }

                string id = TableForExams.CurrentRow.Cells[0].Value.ToString();

                instructionsExams.GetMarksFromExamsID(TableForMarks, id);
                TableForMarks.Columns[1].HeaderText = "ФИО ученика";
                TableForMarks.Columns[2].HeaderText = "Оценка";

                table_update_marksID = Convert.ToInt32(id);
                panelAddMark.Enabled = true;
                CreateMarkButton.Enabled = true;
                DeleteMark.Enabled = true;

                SQLConnect.Connections.Close();
            }
            catch (Exception)
            {
                panelAddMark.Enabled = false;
                CreateMarkButton.Enabled = false;
                DeleteMark.Enabled = false;
                buttonDelCancelMark.Enabled = false;

                MessageBox.Show("вне индекса");
                SQLConnect.Connections.Close();
            }
        }

        

        private void CreateExamButton_Click(object sender, EventArgs e)
        {
            if (ExamLabel.Text != "")
            {
                try
                {
                    instructionsExams.UploadInExam(SubjectSelectionForExams, DateOfExam, ExamLabel.Text);
                    instructionsExams.FillTableExams(TableForExams, table_update_examsID);
                    ExamLabel.Text = "";
                    MessageBox.Show("Экзамен успешно добавлен");

                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Проверьте ввод данных\n{ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Не все данные введены");
            }
        }

        private void DeleteExam_Click(object sender, EventArgs e)
        {
            DeleteExam.Enabled = false;
            DeleteMark.Enabled = false;
            CreateExamButton.Enabled = false;
            CreateMarkButton.Enabled = false;
            panelAddExam.Enabled = false;
            panelAddMark.Enabled = false;
            buttonDelCancelExam.Enabled = true;
            buttonDelCancelMark.Enabled = false;
            TableForExams.CellMouseClick += TableForExams_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку зкамена, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForExams_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForExams.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForExams.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int examId))
            {
                MessageBox.Show("Не удалось определить ID экзамена.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить экзамен?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Удаление из БД
                instructionsExams.DeleteExamData(examId);
                instructionsExams.FillTableExams(TableForExams, table_update_examsID);

                TableForMarks.DataSource = null;

                MessageBox.Show("Экзамен успешно удалён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении экзамена:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                DeleteExam.Enabled = true;
                CreateExamButton.Enabled = true;
                panelAddExam.Enabled = true;
                TableForExams.CellMouseClick -= TableForExams_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;

                buttonDelCancelExam.Enabled = false;
            }

        }

        private void buttonDelCancelExam_Click(object sender, EventArgs e)
        {
            DeleteExam.Enabled = true;
            CreateExamButton.Enabled = true;
            panelAddExam.Enabled = true;
            TableForExams.CellMouseClick -= TableForExams_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;

            buttonDelCancelExam.Enabled = false;
        }

        //
        // Marks
        //
        private void TableForMarks_CellClick(object sender, DataGridViewCellEventArgs e) {}

        private void CreateMarkButton_Click(object sender, EventArgs e)
        {
            try
            {
                instructionsMarks.UploadInMark(table_update_marksID, StudentSelectionForMark, MarkSelection);
                instructionsExams.GetMarksFromExamsID(TableForMarks, table_update_marksID.ToString());

                MessageBox.Show("Оценка успешно добавлена");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Проверьте ввод данных\n{ex.Message}");
            }
        }

        private void DeleteMark_Click(object sender, EventArgs e)
        {
            ExamsGroupComboBox.Enabled = false;

            DeleteExam.Enabled = false;
            DeleteMark.Enabled = false;
            CreateExamButton.Enabled = false;
            CreateMarkButton.Enabled = false;
            panelAddExam.Enabled = false;
            panelAddMark.Enabled = false;
            buttonDelCancelExam.Enabled = false;
            buttonDelCancelMark.Enabled = true;
            TableForExams.Enabled = false;
            TableForMarks.CellMouseClick += TableForMarks_MouseClick;
            GuideMessageLabel.Text = "* Нажмите на строку оценки, которую хотите удалить    * Нажмите Отменить для отмены удаления";
            GuideMessageLabel.Visible = true;
        }

        private void TableForMarks_MouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= TableForMarks.Rows.Count)
                return;

            // Получаем строку
            DataGridViewRow row = TableForMarks.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || !int.TryParse(row.Cells[0].Value.ToString(), out int markId))
            {
                MessageBox.Show("Не удалось определить ID оценки.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить оценку?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
                return;

            try
            {
                // Удаление из БД
                instructionsMarks.DeleteMarkData(markId);
                instructionsExams.GetMarksFromExamsID(TableForMarks, table_update_marksID.ToString());

                MessageBox.Show("Оценка успешно удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении оценки:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                ExamsGroupComboBox.Enabled = true;

                DeleteExam.Enabled = true;
                DeleteMark.Enabled = true;
                CreateExamButton.Enabled = true;
                CreateMarkButton.Enabled = true;
                panelAddExam.Enabled = true;
                panelAddMark.Enabled = true;
                buttonDelCancelExam.Enabled = false;
                buttonDelCancelMark.Enabled = false;
                TableForExams.Enabled = true;
                TableForMarks.CellMouseClick -= TableForMarks_MouseClick;
                GuideMessageLabel.Text = "_empty";
                GuideMessageLabel.Visible = false;
            }

        }

        private void buttonDelCancelMark_Click(object sender, EventArgs e)
        {
            ExamsGroupComboBox.Enabled = true;

            DeleteExam.Enabled = true;
            DeleteMark.Enabled = true;
            CreateExamButton.Enabled = true;
            CreateMarkButton.Enabled = true;
            panelAddExam.Enabled = true;
            panelAddMark.Enabled = true;
            buttonDelCancelExam.Enabled = false;
            buttonDelCancelMark.Enabled = false;
            TableForExams.Enabled = true;
            TableForMarks.CellMouseClick -= TableForMarks_MouseClick;
            GuideMessageLabel.Text = "_empty";
            GuideMessageLabel.Visible = false;
        }
    }
}
