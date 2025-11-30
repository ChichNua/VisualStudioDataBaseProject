using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FirebirdSql.Data.FirebirdClient;
using System.Windows.Forms;
using System.IO;
using System.Drawing.Imaging;
using System.Drawing;

namespace CursedWork
{
    class OperationWitchStudent
    {
        private SQLConnect con = new SQLConnect();

        private DataTable StudentTable = new DataTable();
        private DataTable StudentKr = new DataTable();
        private DataTable helperStud = new DataTable();
        private DataTable StudentComboBox = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }

        public void FillTableStudent(DataGridView Student)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            StudentTable.Clear();
            FbCommand GetTable = new FbCommand(
                "SELECT s.ID, s.PHOTO, s.NAME, s.LASTNAME, s.PATRONYMIC, s.BIRTHDAY, g.label AS GROUP_LABEL, s.PHONE " +
                "FROM STUDENTS s " +
                "LEFT JOIN \"GROUPS\" g ON s.GROUP_ID = g.ID " +
                "ORDER BY s.ID ASC;",
                SQLConnect.Connections
            ); 
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            StudentTable.Load(ReadDate);
            Student.DataSource = StudentTable;
            Student.Columns[0].Visible = false;
            Student.Columns[1].Visible = false;
            SQLConnect.Connections.Close();
        }

        public void UploadInStudent(
                string name, 
                string lastname, 
                string patronymic, 
                DateTime birthday, 
                ComboBox group_id, 
                string phone_number, 
                OpenFileDialog photo
            )
        {
            if (string.IsNullOrEmpty(photo.FileName) || !File.Exists(photo.FileName))
                throw new InvalidOperationException("Файл не выбран или не существует.");
            try
            {
                using (var img = Image.FromFile(photo.FileName))
                {
                    if (img.RawFormat.Equals(ImageFormat.MemoryBmp))
                        throw new NotSupportedException("Неподдерживаемый формат изображения.");
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Выбранный файл не является корректным изображением.", ex);
            }

            byte[] buffer = File.ReadAllBytes(photo.FileName);

            object groupIdValue = group_id.SelectedValue;
            if (groupIdValue == null || groupIdValue == DBNull.Value)
            {
                throw new ArgumentException("Группа не выбрана.");
            }

            string sql = @"
                INSERT INTO STUDENTS (NAME, LASTNAME, PATRONYMIC, BIRTHDAY, GROUP_ID, PHONE, PHOTO)
                VALUES (@name, @lastname, @patronymic, @birthday, @groupId, @phone, @photo)";

            using (var cmd = new FbCommand(sql, SQLConnect.Connections))
            {
                cmd.Parameters.AddWithValue("@name", name ?? "");
                cmd.Parameters.AddWithValue("@lastname", lastname ?? "");
                cmd.Parameters.AddWithValue("@patronymic", patronymic ?? "");
                cmd.Parameters.AddWithValue("@birthday", birthday); 
                cmd.Parameters.AddWithValue("@groupId", groupIdValue);
                cmd.Parameters.AddWithValue("@phone", phone_number ?? "");
                cmd.Parameters.AddWithValue("@photo", buffer); 
                SQLConnect.Connections.Open();
                try
                {
                    cmd.ExecuteNonQuery();
                }
                finally
                {
                    SQLConnect.Connections.Close();
                }
            }
        }

        public void DeleteStudentData(int id_s) 
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                // Удаляем записи из MARKS
                FbCommand deleteMarks = new FbCommand(
                    "DELETE FROM MARKS WHERE STUDENT_ID = @studentId",
                    SQLConnect.Connections);
                deleteMarks.Parameters.AddWithValue("@studentId", id_s);
                deleteMarks.ExecuteNonQuery();
                
                // Удаляем записи из JOURNAL
                FbCommand deleteJournal = new FbCommand(
                    "DELETE FROM JOURNAL WHERE STUDENT_ID = @studentId",
                    SQLConnect.Connections);
                deleteJournal.Parameters.AddWithValue("@studentId", id_s);
                deleteJournal.ExecuteNonQuery();

                // Удаляем студента
                FbCommand deleteStudent = new FbCommand(
                    "DELETE FROM STUDENTS WHERE ID = @studentId",
                    SQLConnect.Connections);
                deleteStudent.Parameters.AddWithValue("@studentId", id_s);
                deleteStudent.ExecuteNonQuery();
            }
            finally
            {
                SQLConnect.Connections.Close();
            }
            /*
            SQLConnect.Connections.Open();
            FbCommand DeleteStudent = new FbCommand($"delete from students where students.id = {id_s}", SQLConnect.Connections);
            DeleteStudent.CommandType = CommandType.Text;
            DeleteStudent.ExecuteNonQuery();
            SQLConnect.Connections.Close();
            */
        }

        public void GetStudentForJournal(ComboBox StudentSelectionForJournal, int groupId)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            StudentComboBox.Clear();

            FbCommand GetTable = new FbCommand(@"
                SELECT 
                    ID,
                    LASTNAME || ' ' || NAME || ' ' || PATRONYMIC AS STUDENT_FIO
                FROM STUDENTS 
                WHERE GROUP_ID = @groupId 
                ORDER BY LASTNAME, NAME ASC
            ", SQLConnect.Connections);

            GetTable.Parameters.AddWithValue("@groupId", groupId);
            GetTable.CommandType = CommandType.Text;

            FbDataReader ReadDate = GetTable.ExecuteReader();
            StudentComboBox.Load(ReadDate);

            StudentSelectionForJournal.DataSource = StudentComboBox;
            StudentSelectionForJournal.DisplayMember = "STUDENT_FIO";
            StudentSelectionForJournal.ValueMember = "ID";

            SQLConnect.Connections.Close();
        }
    }
}
