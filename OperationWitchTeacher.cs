using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FirebirdSql.Data.FirebirdClient;
using System.Windows.Forms;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

namespace CursedWork
{
    class OperationWitchTeacher
    {
        private DataTable TeacherTable = new DataTable();
        private DataTable TeacherComboBox = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }

        public void FillTableTeacher(DataGridView Teacher)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            TeacherTable.Clear();
            FbCommand GetTable = new FbCommand(
                "SELECT ID, PHOTO, NAME, LASTNAME, PATRONYMIC, SPECIALIZATION, PHONE " +
                "FROM TEACHERS " +
                "ORDER BY ID ASC;",
                SQLConnect.Connections
            );
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            TeacherTable.Load(ReadDate);
            Teacher.DataSource = TeacherTable;
            Teacher.Columns[0].Visible = false;
            Teacher.Columns[1].Visible = false;
            SQLConnect.Connections.Close();
        }

        public void UploadInTeacher(
                string name,
                string lastname,
                string patronymic,
                ComboBox specialization,
                string phone_number,
                OpenFileDialog photo
            )
        {
            if (photo == null || string.IsNullOrEmpty(photo.FileName) || !File.Exists(photo.FileName))
                throw new InvalidOperationException("Фото не выбрано или файл не существует.");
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
                throw new InvalidOperationException("Некорректный файл изображения.", ex);
            }

            byte[] buffer = File.ReadAllBytes(photo.FileName);

            string selectedSpecialization = specialization.Text?.Trim();
            if (string.IsNullOrEmpty(selectedSpecialization))
            {
                throw new ArgumentException("Специализация не выбрана. Выберите значение из списка.");
            }

            string sql = @"
                INSERT INTO TEACHERS (NAME, LASTNAME, PATRONYMIC, SPECIALIZATION, PHONE, PHOTO)
                VALUES (@name, @lastname, @patronymic, @specialization, @phone, @photo)";

            using (var cmd = new FbCommand(sql, SQLConnect.Connections))
            {
                cmd.Parameters.AddWithValue("@name", name ?? "");
                cmd.Parameters.AddWithValue("@lastname", lastname ?? "");
                cmd.Parameters.AddWithValue("@patronymic", patronymic ?? "");
                cmd.Parameters.AddWithValue("@specialization", selectedSpecialization); 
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

        public void DeleteTeacherData(int id_t)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                // Удаляем записи из JOURNAL
                using (var cmd = new FbCommand("DELETE FROM JOURNAL WHERE TEACHER_ID = @teacherId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@teacherId", id_t);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем оценки (MARKS)
                using (var cmd = new FbCommand(@"
                    DELETE FROM MARKS 
                    WHERE EXAM_ID IN (
                        SELECT ID FROM EXAMS WHERE TEACHER_ID = @teacherId
                )", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@teacherId", id_t);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем экзамены (EXAMS)
                using (var cmd = new FbCommand("DELETE FROM EXAMS WHERE TEACHER_ID = @teacherId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@teacherId", id_t);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем предметы (SUBJECTS)
                using (var cmd = new FbCommand("DELETE FROM SUBJECTS WHERE TEACHER_ID = @teacherId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@teacherId", id_t);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем самого учителя
                using (var cmd = new FbCommand("DELETE FROM TEACHERS WHERE ID = @teacherId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@teacherId", id_t);
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                SQLConnect.Connections.Close();
            }

            /*
            SQLConnect.Connections.Open();
            FbCommand DeleteTeacher = new FbCommand($"delete from teachers where teachers.id = {id_t}", SQLConnect.Connections);
            DeleteTeacher.CommandType = CommandType.Text;
            DeleteTeacher.ExecuteNonQuery();
            SQLConnect.Connections.Close();
            */
        }

        public void GetTableTeacher(ComboBox TeachersSelection)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            TeacherComboBox.Clear();
            FbCommand GetTable = new FbCommand(
                "SELECT ID, LASTNAME || ' ' || NAME || ' ' || PATRONYMIC AS LABEL from TEACHERS ORDER BY id ASC;",
                SQLConnect.Connections
            );
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            TeacherComboBox.Load(ReadDate);
            TeachersSelection.DataSource = TeacherComboBox;

            // Устанавливаем источник данных
            TeachersSelection.DataSource = TeacherComboBox;
            TeachersSelection.DisplayMember = "LABEL";
            TeachersSelection.ValueMember = "ID";

            SQLConnect.Connections.Close();
        }
    }
}
