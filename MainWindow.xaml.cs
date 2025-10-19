using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using System.Security.Cryptography;

namespace PR_7
{
    public partial class MainWindow : Window
    {
        private string doctorsPath;
        private string patientsPath;
        private Doctor currentDoctor;
        private Patient currentPatient;
        private Patient originalPatient;

        public MainWindow()
        {
            try
            {
                InitializeComponent();
                InitializeApplication();
            }
            catch (Exception ex)
            {
                ShowError("Критическая ошибка при запуске приложения", ex);
                Application.Current.Shutdown();
            }
        }

        private void InitializeApplication()
        {
            try
            {
                doctorsPath = Path.Combine(AppContext.BaseDirectory, @"files\doctors\");
                patientsPath = Path.Combine(AppContext.BaseDirectory, @"files\patients\");

                CreateDirectoriesWithCheck();

                currentDoctor = (Doctor)Resources["CurrentDoctor"];
                currentPatient = (Patient)Resources["CurrentPatient"];
                originalPatient = (Patient)Resources["OriginalPatient"];

                UpdateSystemInfo();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при инициализации приложения", ex);
                throw;
            }
        }

        private void CreateDirectoriesWithCheck()
        {
            try
            {
                Directory.CreateDirectory(doctorsPath);
                Directory.CreateDirectory(patientsPath);
            }
            catch (Exception ex)
            {
                throw new Exception("Невозможно создать рабочие директории", ex);
            }
        }

        #region Doctor Management

        private void Add_Doctor(object sender, RoutedEventArgs e)
        {
            try
            {
                ValidateDoctorData();

                string doctorId = GenerateDoctorId();
                string filename = $"D_{doctorId}.json";
                string fullPath = Path.Combine(doctorsPath, filename);

                var doctorData = new
                {
                    Name = SanitizeInput(currentDoctor.Name),
                    LastName = SanitizeInput(currentDoctor.LastName),
                    MiddleName = SanitizeInput(currentDoctor.MiddleName),
                    Specialisation = SanitizeInput(currentDoctor.Specialisation),
                    Password = SanitizeInput(currentDoctor.Password)
                };

                SaveJsonToFile(fullPath, doctorData);

                MessageBox.Show($"Пользователь добавлен. ID: {doctorId}", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                UpdateSystemInfo();
                ClearDoctorForm();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при добавлении доктора", ex);
            }
        }

        private void ValidateDoctorData()
        {
            if (string.IsNullOrWhiteSpace(currentDoctor.Name) || currentDoctor.Name == "Введите имя" ||
                string.IsNullOrWhiteSpace(currentDoctor.LastName) || currentDoctor.LastName == "Введите Отчество" ||
                string.IsNullOrWhiteSpace(currentDoctor.MiddleName) || currentDoctor.MiddleName == "Введите Фвмилию" ||
                string.IsNullOrWhiteSpace(currentDoctor.Specialisation) || currentDoctor.Specialisation == "Введите специализацию" ||
                string.IsNullOrWhiteSpace(currentDoctor.Password) || currentDoctor.Password == "Введите пароль")
            {
                throw new ValidationException("Все поля должны быть заполнены корректными значениями");
            }

            if (currentDoctor.Password.Length < 4)
            {
                throw new ValidationException("Пароль должен содержать минимум 4 символа");
            }

            if (ContainsDangerousCharacters(currentDoctor.Name) ||
                ContainsDangerousCharacters(currentDoctor.LastName) ||
                ContainsDangerousCharacters(currentDoctor.MiddleName) ||
                ContainsDangerousCharacters(currentDoctor.Specialisation))
            {
                throw new ValidationException("Поля содержат недопустимые символы");
            }
        }

        private void Login_Doctor(object sender, RoutedEventArgs e)
        {
            try
            {
                ValidateLoginInput();

                string filename = $"D_{LoginIdTextBox.Text.Trim()}.json";
                string fullPath = Path.Combine(doctorsPath, filename);

                if (!File.Exists(fullPath))
                {
                    throw new ValidationException("Пользователь с указанным ID не найден");
                }

                string json = File.ReadAllText(fullPath);
                var doctorData = JsonSerializer.Deserialize<Doctor>(json);

                if (doctorData == null)
                {
                    throw new ValidationException("Ошибка чтения данных пользователя");
                }

                if (doctorData.Password != LoginPasswordTextBox.Text.Trim())
                {
                    throw new ValidationException("Неверный пароль");
                }

                UpdateCurrentDoctor(doctorData, LoginIdTextBox.Text.Trim());
                MessageBox.Show("Успешный вход!", "Вход выполнен",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                UpdateSystemInfo();
                ClearLoginForm();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при входе в систему", ex);
            }
        }

        private void ValidateLoginInput()
        {
            if (string.IsNullOrWhiteSpace(LoginIdTextBox.Text))
            {
                throw new ValidationException("Введите ID пользователя");
            }

            if (!int.TryParse(LoginIdTextBox.Text, out int id) || id < 10000 || id > 99999)
            {
                throw new ValidationException("ID пользователя должен быть 5-значным числом");
            }

            if (string.IsNullOrWhiteSpace(LoginPasswordTextBox.Text))
            {
                throw new ValidationException("Введите пароль");
            }
        }

        private void UpdateCurrentDoctor(Doctor doctorData, string doctorId)
        {
            currentDoctor.ID = int.Parse(doctorId);
            currentDoctor.Name = doctorData.Name;
            currentDoctor.LastName = doctorData.LastName;
            currentDoctor.MiddleName = doctorData.MiddleName;
            currentDoctor.Specialisation = doctorData.Specialisation;

            CurrentDoctorInfoTextBlock.Text = $"{doctorData.LastName} {doctorData.Name} {doctorData.MiddleName} - {doctorData.Specialisation}";
        }

        #endregion

        #region Patient Management

        private void Search_Patient(object sender, RoutedEventArgs e)
        {
            try
            {
                ValidateDoctorAuthorization();
                ValidatePatientSearchInput();

                string filename = $"P_{SearchPatientIdTextBox.Text.Trim()}.json";
                string fullPath = Path.Combine(patientsPath, filename);

                if (!File.Exists(fullPath))
                {
                    throw new ValidationException("Пациент с указанным ID не найден");
                }

                string json = File.ReadAllText(fullPath);
                var patientData = JsonSerializer.Deserialize<Patient>(json);

                if (patientData == null)
                {
                    throw new ValidationException("Ошибка чтения данных пациента");
                }

                UpdatePatientData(patientData);
                MessageBox.Show("Пациент найден", "Поиск выполнен",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при поиске пациента", ex);
            }
        }

        private void ValidatePatientSearchInput()
        {
            if (string.IsNullOrWhiteSpace(SearchPatientIdTextBox.Text))
            {
                throw new ValidationException("Введите ID пациента");
            }

            if (!int.TryParse(SearchPatientIdTextBox.Text, out int id) || id < 1000000 || id > 9999999)
            {
                throw new ValidationException("ID пациента должен быть 7-значным числом");
            }
        }

        private void UpdatePatientData(Patient patientData)
        {
            currentPatient.Name = patientData.Name;
            currentPatient.LastName = patientData.LastName;
            currentPatient.MiddleName = patientData.MiddleName;
            currentPatient.Birthday = patientData.Birthday;
            currentPatient.LastAppointment = patientData.LastAppointment;
            currentPatient.LastDoctor = patientData.LastDoctor;
            currentPatient.Diagnosis = patientData.Diagnosis;
            currentPatient.Recommendations = patientData.Recommendations;

            originalPatient.Name = patientData.Name;
            originalPatient.LastName = patientData.LastName;
            originalPatient.MiddleName = patientData.MiddleName;
            originalPatient.Birthday = patientData.Birthday;
            originalPatient.LastAppointment = patientData.LastAppointment;
            originalPatient.LastDoctor = patientData.LastDoctor;
            originalPatient.Diagnosis = patientData.Diagnosis;
            originalPatient.Recommendations = patientData.Recommendations;

            UpdateLastDoctorInfo(patientData.LastDoctor);
        }

        private void Add_Patient(object sender, RoutedEventArgs e)
        {
            try
            {
                ValidateDoctorAuthorization();
                ValidatePatientData();

                string patientId = GeneratePatientId();
                string filename = $"P_{patientId}.json";
                string fullPath = Path.Combine(patientsPath, filename);

                var patientData = new
                {
                    Name = SanitizeInput(currentPatient.Name),
                    LastName = SanitizeInput(currentPatient.LastName),
                    MiddleName = SanitizeInput(currentPatient.MiddleName),
                    Birthday = currentPatient.Birthday,
                    LastAppointment = DateTime.Now,
                    LastDoctor = currentDoctor.ID,
                    Diagnosis = SanitizeInput(currentPatient.Diagnosis),
                    Recommendations = SanitizeInput(currentPatient.Recommendations)
                };

                SaveJsonToFile(fullPath, patientData);

                MessageBox.Show($"Пациент добавлен. ID: {patientId}", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                UpdateSystemInfo();
                ClearPatientForm();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при добавлении пациента", ex);
            }
        }

        private void ValidatePatientData()
        {
            if (string.IsNullOrWhiteSpace(currentPatient.Name) || currentPatient.Name == "Введите имя" ||
                string.IsNullOrWhiteSpace(currentPatient.LastName) || currentPatient.LastName == "Введите фамилию" ||
                string.IsNullOrWhiteSpace(currentPatient.MiddleName) || currentPatient.MiddleName == "Введите отчество")
            {
                throw new ValidationException("ФИО пациента должны быть заполнены");
            }

            if (currentPatient.Birthday > DateTime.Now)
            {
                throw new ValidationException("Дата рождения не может быть в будущем");
            }

            if (currentPatient.Birthday < DateTime.Now.AddYears(-150))
            {
                throw new ValidationException("Дата рождения указана некорректно");
            }

            if (ContainsDangerousCharacters(currentPatient.Name) ||
                ContainsDangerousCharacters(currentPatient.LastName) ||
                ContainsDangerousCharacters(currentPatient.MiddleName) ||
                ContainsDangerousCharacters(currentPatient.Diagnosis) ||
                ContainsDangerousCharacters(currentPatient.Recommendations))
            {
                throw new ValidationException("Поля содержат недопустимые символы");
            }
        }

        private void Update_Patient(object sender, RoutedEventArgs e)
        {
            try
            {
                ValidateDoctorAuthorization();
                ValidatePatientUpdate();

                string filename = $"P_{SearchPatientIdTextBox.Text.Trim()}.json";
                string fullPath = Path.Combine(patientsPath, filename);

                var patientData = new
                {
                    Name = SanitizeInput(currentPatient.Name),
                    LastName = SanitizeInput(currentPatient.LastName),
                    MiddleName = SanitizeInput(currentPatient.MiddleName),
                    Birthday = currentPatient.Birthday,
                    LastAppointment = DateTime.Now,
                    LastDoctor = currentDoctor.ID,
                    Diagnosis = SanitizeInput(currentPatient.Diagnosis),
                    Recommendations = SanitizeInput(currentPatient.Recommendations)
                };

                SaveJsonToFile(fullPath, patientData);

                originalPatient.Name = currentPatient.Name;
                originalPatient.LastName = currentPatient.LastName;
                originalPatient.MiddleName = currentPatient.MiddleName;
                originalPatient.Birthday = currentPatient.Birthday;
                originalPatient.Diagnosis = currentPatient.Diagnosis;
                originalPatient.Recommendations = currentPatient.Recommendations;

                MessageBox.Show("Информация о пациенте обновлена", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                UpdateSystemInfo();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при обновлении пациента", ex);
            }
        }

        private void ValidatePatientUpdate()
        {
            if (string.IsNullOrWhiteSpace(SearchPatientIdTextBox.Text))
            {
                throw new ValidationException("Сначала найдите пациента");
            }

            ValidatePatientData();
        }

        private void Reset_Patient(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SearchPatientIdTextBox.Text))
                {
                    MessageBox.Show("Сначала найдите пациента", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                currentPatient.Name = originalPatient.Name;
                currentPatient.LastName = originalPatient.LastName;
                currentPatient.MiddleName = originalPatient.MiddleName;
                currentPatient.Birthday = originalPatient.Birthday;
                currentPatient.Diagnosis = originalPatient.Diagnosis;
                currentPatient.Recommendations = originalPatient.Recommendations;

                MessageBox.Show("Изменения сброшены", "Сброс",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при сбросе изменений", ex);
            }
        }

        #endregion

        #region Helper Methods

        private void ValidateDoctorAuthorization()
        {
            if (currentDoctor.ID == 0)
            {
                throw new ValidationException("Сначала войдите в систему как доктор");
            }
        }

        private string GenerateDoctorId()
        {
            Random rnd = new Random();
            string id;
            int attempts = 0;
            const int maxAttempts = 1000;

            do
            {
                id = rnd.Next(10000, 99999).ToString();
                attempts++;

                if (attempts > maxAttempts)
                {
                    throw new Exception("Не удалось сгенерировать уникальный ID доктора");
                }
            }
            while (File.Exists(Path.Combine(doctorsPath, $"D_{id}.json")));

            return id;
        }

        private string GeneratePatientId()
        {
            Random rnd = new Random();
            string id;
            int attempts = 0;
            const int maxAttempts = 10000;

            do
            {
                id = rnd.Next(1000000, 9999999).ToString();
                attempts++;

                if (attempts > maxAttempts)
                {
                    throw new Exception("Не удалось сгенерировать уникальный ID пациента");
                }
            }
            while (File.Exists(Path.Combine(patientsPath, $"P_{id}.json")));

            return id;
        }

        private void UpdateLastDoctorInfo(int doctorId)
        {
            try
            {
                string filename = $"D_{doctorId}.json";
                string fullPath = Path.Combine(doctorsPath, filename);

                if (File.Exists(fullPath))
                {
                    string json = File.ReadAllText(fullPath);
                    var doctorData = JsonSerializer.Deserialize<Doctor>(json);
                    if (doctorData != null)
                    {
                        LastDoctorInfoTextBlock.Text = $"{doctorData.LastName} {doctorData.Name} {doctorData.MiddleName}";
                    }
                    else
                    {
                        LastDoctorInfoTextBlock.Text = "Доктор не найден";
                    }
                }
                else
                {
                    LastDoctorInfoTextBlock.Text = "Доктор не найден";
                }
            }
            catch (Exception ex)
            {
                LastDoctorInfoTextBlock.Text = "Ошибка загрузки информации";
                Debug.WriteLine($"Error loading doctor info: {ex.Message}");
            }
        }

        private void SaveJsonToFile(string path, object data)
        {
            try
            {
                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                });

                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(tempPath, path);
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка сохранения файла", ex);
            }
        }

        private bool ContainsDangerousCharacters(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            char[] dangerousChars = { '<', '>', '|', '\"', ':', '?', '*' };
            return input.IndexOfAny(dangerousChars) >= 0;
        }

        private string SanitizeInput(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            char[] dangerousChars = { '<', '>', '|', '\"', ':', '?', '*' };
            foreach (char c in dangerousChars)
            {
                input = input.Replace(c.ToString(), "");
            }

            return input.Trim();
        }

        private void ClearDoctorForm()
        {
            currentDoctor.Name = "Введите имя";
            currentDoctor.LastName = "Введите Фамилию";
            currentDoctor.MiddleName = "Введите Отчество";
            currentDoctor.Specialisation = "Введите специализацию";
            currentDoctor.Password = "Введите пароль";
        }

        private void ClearPatientForm()
        {
            currentPatient.Name = "Введите имя";
            currentPatient.LastName = "Введите фамилию";
            currentPatient.MiddleName = "Введите отчество";
            currentPatient.Birthday = DateTime.Now;
            currentPatient.Diagnosis = "Введите диагноз";
            currentPatient.Recommendations = "Введите рекомендации";
        }

        private void ClearLoginForm()
        {
            LoginIdTextBox.Clear();
            LoginPasswordTextBox.Clear();
        }

        private void ShowError(string message, Exception ex)
        {
            string detailedMessage = $"{message}\n\nДетали ошибки: {ex.Message}";
            MessageBox.Show(detailedMessage, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            Debug.WriteLine($"ERROR: {message}");
            Debug.WriteLine($"EXCEPTION: {ex}");
        }

        #endregion

        #region UI Event Handlers

        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is TextBox textBox && textBox.Foreground == Brushes.Gray)
                {
                    textBox.Text = "";
                    textBox.Foreground = Brushes.Black;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error in TextBox_GotFocus: {ex.Message}");
            }
        }

        private void TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is TextBox textBox && string.IsNullOrWhiteSpace(textBox.Text))
                {
                    textBox.Foreground = Brushes.Gray;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error in TextBox_LostFocus: {ex.Message}");
            }
        }

        private void UpdateSystemInfo()
        {
            try
            {
                int doctorCount = 0;
                int patientCount = 0;

                if (Directory.Exists(doctorsPath))
                {
                    doctorCount = Directory.GetFiles(doctorsPath, "D_*.json").Length;
                }

                if (Directory.Exists(patientsPath))
                {
                    patientCount = Directory.GetFiles(patientsPath, "P_*.json").Length;
                }

                int totalCount = doctorCount + patientCount;
                SystemInfoTextBlock.Text = $"Всего файлов: {totalCount} | Докторов: {doctorCount} | Пациентов: {patientCount}";
            }
            catch (Exception ex)
            {
                SystemInfoTextBlock.Text = "Ошибка обновления системной информации";
                Debug.WriteLine($"Error updating system info: {ex.Message}");
            }
        }

        #endregion
    }

    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}