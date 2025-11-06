using System;
using System.Collections.Generic;

namespace GestionEstudiante
{
    // Clase para resultados de operaciones
    public class OperationResult
    {
        public string Message { get; set; }
        public bool Success { get; set; }
        public dynamic Data { get; set; } 

        public OperationResult(string message, bool success, dynamic data = null)
        {
            Message = message;
            Success = success;
            Data = data;
        }

        public static OperationResult Ok(string message, dynamic data = null) => new OperationResult(message, true, data);
        public static OperationResult Fail(string message) => new OperationResult(message, false, null);

        public override string ToString() => $"OperationResult{{ Success={Success}, Message='{Message}', Data={Data} }}";
    }

    // ---------- Abstracción: Estudiante ----------
    public abstract class Student
    {
        public string Id { get; protected set; }
        public string FirstName { get; protected set; }
        public string LastName { get; protected set; }
        protected List<double> Exams { get; } = new List<double>();
        protected List<double> Practices { get; } = new List<double>();

        protected Student(string id, string firstName, string lastName)
        {
            Id = id?.Trim() ?? "";
            FirstName = firstName?.Trim() ?? "";
            LastName = lastName?.Trim() ?? "";
        }

        public string FullName => $"{FirstName} {LastName}";

        public void AddExam(double grade) => Exams.Add(grade);
        public void AddPractice(double grade) => Practices.Add(grade);

        protected double Average(List<double> list)
        {
            if (list.Count == 0) return 0.0;
            double sum = 0;
            foreach (var v in list) sum += v;
            return sum / list.Count;
        }

        public double AverageExams() => Average(Exams);
        public double AveragePractices() => Average(Practices);

        // Método polimórfico
        public abstract double CalculateFinalGrade();

        public override string ToString()
            => $"{GetType().Name} - {FullName} ({Id}) - Final: {CalculateFinalGrade():F2}";
    }

    // ---------- Presencial ----------
    public class PresencialStudent : Student
    {
        public PresencialStudent(string id, string firstName, string lastName) : base(id, firstName, lastName) { }

        // Ejemplo: Exámenes 70% - Prácticas 30%
        public override double CalculateFinalGrade()
        {
            double e = AverageExams();
            double p = AveragePractices();
            return e * 0.70 + p * 0.30;
        }
    }

    // ---------- Distancia ----------
    public class DistanciaStudent : Student
    {
        public DistanciaStudent(string id, string firstName, string lastName) : base(id, firstName, lastName) { }

        // Ejemplo: Exámenes 60% - Prácticas 40%
        public override double CalculateFinalGrade()
        {
            double e = AverageExams();
            double p = AveragePractices();
            return e * 0.60 + p * 0.40;
        }
    }

    // ---------- Grupo ----------
    public class Group
    {
        public string GroupId { get; private set; }
        private readonly List<Student> _students = new List<Student>();

        public Group(string groupId)
        {
            GroupId = groupId;
        }

        public OperationResult AddStudent(Student s)
        {
            if (s == null) return OperationResult.Fail("Estudiante inválido.");
            foreach (var st in _students)
            {
                if (string.Equals(st.Id, s.Id, StringComparison.OrdinalIgnoreCase))
                    return OperationResult.Fail($"Ya existe un estudiante con ID: {s.Id}");
            }
            _students.Add(s);
            return OperationResult.Ok($"Estudiante agregado al grupo {GroupId}", s);
        }

        public IReadOnlyList<Student> Students => _students.AsReadOnly();

        public OperationResult FindStudentById(string id)
        {
            foreach (var s in _students)
                if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
                    return OperationResult.Ok("Encontrado", s);
            return OperationResult.Fail("Estudiante no encontrado en el grupo " + GroupId);
        }

        public OperationResult ListGrades()
        {
            if (_students.Count == 0) return OperationResult.Fail("No hay estudiantes en el grupo " + GroupId);

            var lines = new List<string>();
            lines.Add($"Listado de calificaciones - Grupo {GroupId}");
            lines.Add(string.Format("{0,-10} {1,-25} {2,8}", "ID", "Nombre", "Final"));
            foreach (var s in _students)
            {
                lines.Add(string.Format("{0,-10} {1,-25} {2,8:F2}", s.Id, s.FullName, s.CalculateFinalGrade()));
            }
            return OperationResult.Ok("Listado generado", lines);
        }

        public OperationResult PercentageApproved(double passingGrade)
        {
            if (_students.Count == 0) return OperationResult.Fail("No hay estudiantes en el grupo " + GroupId);
            int total = _students.Count;
            int approved = 0;
            foreach (var s in _students) if (s.CalculateFinalGrade() >= passingGrade) approved++;
            double percent = (approved * 100.0) / total;
            var data = new Dictionary<string, object>
            {
                ["groupId"] = GroupId,
                ["total"] = total,
                ["approved"] = approved,
                ["percentage"] = percent
            };
            return OperationResult.Ok("Cálculo realizado", data);
        }
    }

    // ---------- Asignatura ----------
    public class Subject
    {
        public string Code { get; private set; }
        public string Name { get; private set; }
        private readonly Dictionary<string, Group> _groups = new Dictionary<string, Group>();

        public Subject(string code, string name)
        {
            Code = (code ?? "").Trim();
            Name = (name ?? "").Trim();
        }

        public OperationResult AddGroup(string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId)) return OperationResult.Fail("ID de grupo inválido.");
            if (_groups.ContainsKey(groupId)) return OperationResult.Fail("El grupo ya existe: " + groupId);
            var g = new Group(groupId);
            _groups[groupId] = g;
            return OperationResult.Ok("Grupo agregado: " + groupId, g);
        }

        public OperationResult GetGroup(string groupId)
        {
            if (_groups.TryGetValue(groupId, out var g)) return OperationResult.Ok("Grupo encontrado", g);
            return OperationResult.Fail("Grupo no encontrado: " + groupId);
        }

        public IEnumerable<Group> ListGroups() => _groups.Values;

        public override string ToString() => $"{Code} - {Name} (Grupos: {_groups.Count})";
    }

    // ---------- Docente ----------
    public class Teacher
    {
        public string Name { get; private set; }
        private readonly Dictionary<string, Subject> _subjects = new Dictionary<string, Subject>();

        public Teacher(string name) => Name = name;

        public OperationResult AddSubject(Subject s)
        {
            if (s == null) return OperationResult.Fail("Asignatura inválida.");
            if (_subjects.ContainsKey(s.Code)) return OperationResult.Fail("Asignatura ya existe: " + s.Code);
            _subjects[s.Code] = s;
            return OperationResult.Ok("Asignatura agregada: " + s.Code, s);
        }

        public OperationResult GetSubject(string code)
        {
            if (_subjects.TryGetValue(code, out var s)) return OperationResult.Ok("Asignatura encontrada", s);
            return OperationResult.Fail("Asignatura no encontrada: " + code);
        }

        public IEnumerable<Subject> ListSubjects() => _subjects.Values;
    }

    // ---------- Programa Consola ----------
    class Program
    {
        static Teacher teacher;
        static void Main(string[] args)
        {
            Console.WriteLine("==== Sistema de Gestión de Estudiantes por Asignatura ====");
            Console.Write("Nombre del docente: ");
            var teacherName = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(teacherName)) teacherName = "Docente";
            teacher = new Teacher(teacherName.Trim());

            bool exit = false;
            while (!exit)
            {
                ShowMenu();
                int option = ReadInt("Seleccione opción: ");
                switch (option)
                {
                    case 1: AddSubjectInteractive(); break;
                    case 2: AddGroupInteractive(); break;
                    case 3: AddStudentInteractive(); break;
                    case 4: RegisterGradeInteractive(); break;
                    case 5: ListGradesInteractive(); break;
                    case 6: CalculatePercentageInteractive(); break;
                    case 7: ListAllSubjects(); break;
                    case 0: exit = true; Console.WriteLine("Saliendo... ¡Hasta luego!"); break;
                    default: Console.WriteLine("Opción inválida."); break;
                }
            }
        }

        static void ShowMenu()
        {
            Console.WriteLine($"\nDocente: {teacher.Name}");
            Console.WriteLine("1) Agregar asignatura");
            Console.WriteLine("2) Agregar grupo a una asignatura");
            Console.WriteLine("3) Agregar estudiante a un grupo");
            Console.WriteLine("4) Registrar calificación (examen/práctica)");
            Console.WriteLine("5) Mostrar listado de calificaciones por grupo");
            Console.WriteLine("6) Calcular % aprobados por grupo (nota >= 70)");
            Console.WriteLine("7) Listar asignaturas y grupos");
            Console.WriteLine("0) Salir");
        }

        static void AddSubjectInteractive()
        {
            Console.Write("Código de la asignatura: ");
            var code = Console.ReadLine()?.Trim();
            Console.Write("Nombre de la asignatura: ");
            var name = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine(OperationResult.Fail("Código y nombre requeridos").Message);
                return;
            }
            var res = teacher.AddSubject(new Subject(code, name));
            Console.WriteLine(res.Message);
        }

        static void AddGroupInteractive()
        {
            Console.Write("Código de la asignatura: ");
            var code = Console.ReadLine()?.Trim();
            var sres = teacher.GetSubject(code);
            if (!sres.Success) { Console.WriteLine(sres.Message); return; }
            var subj = (Subject)sres.Data;
            Console.Write("ID del grupo a crear (ej: G1): ");
            var gid = Console.ReadLine()?.Trim();
            var gres = subj.AddGroup(gid);
            Console.WriteLine(gres.Message);
        }

        static void AddStudentInteractive()
        {
            Console.Write("Código de la asignatura: ");
            var code = Console.ReadLine()?.Trim();
            var sres = teacher.GetSubject(code);
            if (!sres.Success) { Console.WriteLine(sres.Message); return; }
            var subj = (Subject)sres.Data;
            Console.Write("ID del grupo: ");
            var gid = Console.ReadLine()?.Trim();
            var gres = subj.GetGroup(gid);
            if (!gres.Success) { Console.WriteLine(gres.Message); return; }
            var grp = (Group)gres.Data;

            Console.Write("Tipo de estudiante (1=Presencial, 2=Distancia): ");
            int t = ReadInt("");
            Console.Write("ID del estudiante: ");
            var sid = Console.ReadLine()?.Trim();
            Console.Write("Nombre: ");
            var nombre = Console.ReadLine()?.Trim();
            Console.Write("Apellido: ");
            var apellido = Console.ReadLine()?.Trim();

            Student newStudent = (t == 1) ? new PresencialStudent(sid, nombre, apellido) as Student
                                          : new DistanciaStudent(sid, nombre, apellido) as Student;
            var addRes = grp.AddStudent(newStudent);
            Console.WriteLine(addRes.Message);
        }

        static void RegisterGradeInteractive()
        {
            Console.Write("Código de la asignatura: ");
            var code = Console.ReadLine()?.Trim();
            var sres = teacher.GetSubject(code); if (!sres.Success) { Console.WriteLine(sres.Message); return; }
            var subj = (Subject)sres.Data;

            Console.Write("ID del grupo: ");
            var gid = Console.ReadLine()?.Trim();
            var gres = subj.GetGroup(gid); if (!gres.Success) { Console.WriteLine(gres.Message); return; }
            var grp = (Group)gres.Data;

            Console.Write("ID del estudiante: ");
            var sid = Console.ReadLine()?.Trim();
            var fres = grp.FindStudentById(sid); if (!fres.Success) { Console.WriteLine(fres.Message); return; }
            var st = (Student)fres.Data;

            Console.Write("Tipo de calificación (1=Examen, 2=Práctica): ");
            int type = ReadInt("");
            double grade = ReadDouble("Ingrese la calificación (0-100): ");
            if (grade < 0 || grade > 100) { Console.WriteLine("Calificación inválida."); return; }

            if (type == 1) st.AddExam(grade);
            else st.AddPractice(grade);

            Console.WriteLine($"Calificación registrada para {st.FullName}. Nueva final aproximada: {st.CalculateFinalGrade():F2}");
        }

        static void ListGradesInteractive()
        {
            Console.Write("Código de la asignatura: ");
            var code = Console.ReadLine()?.Trim();
            var sres = teacher.GetSubject(code); if (!sres.Success) { Console.WriteLine(sres.Message); return; }
            var subj = (Subject)sres.Data;

            Console.Write("ID del grupo: ");
            var gid = Console.ReadLine()?.Trim();
            var gres = subj.GetGroup(gid); if (!gres.Success) { Console.WriteLine(gres.Message); return; }
            var grp = (Group)gres.Data;

            var list = grp.ListGrades();
            if (list.Success)
            {
                var lines = (List<string>)list.Data;
                foreach (var line in lines) Console.WriteLine(line);
            }
            else
            {
                Console.WriteLine(list.Message);
            }
        }

        static void CalculatePercentageInteractive()
        {
            Console.Write("Código de la asignatura: ");
            var code = Console.ReadLine()?.Trim();
            var sres = teacher.GetSubject(code); if (!sres.Success) { Console.WriteLine(sres.Message); return; }
            var subj = (Subject)sres.Data;

            Console.Write("ID del grupo: ");
            var gid = Console.ReadLine()?.Trim();
            var gres = subj.GetGroup(gid); if (!gres.Success) { Console.WriteLine(gres.Message); return; }
            var grp = (Group)gres.Data;

            var percent = grp.PercentageApproved(70.0);
            if (!percent.Success) { Console.WriteLine(percent.Message); return; }
            var data = (Dictionary<string, object>)percent.Data;
            Console.WriteLine($"Grupo {data["groupId"]} - Total: {data["total"]}, Aprobados: {data["approved"]}, Porcentaje: {((double)data["percentage"]):F2}%");
        }

        static void ListAllSubjects()
        {
            var subs = teacher.ListSubjects();
            bool any = false;
            foreach (var s in subs)
            {
                any = true;
                Console.WriteLine(" - " + s.ToString());
                foreach (var g in s.ListGroups())
                    Console.WriteLine($"     * Grupo: {g.GroupId} (estudiantes: {g.Students.Count})");
            }
            if (!any) Console.WriteLine("No hay asignaturas registradas.");
        }

        // Lecturas con validación
        static int ReadInt(string prompt)
        {
            if (!string.IsNullOrEmpty(prompt)) Console.Write(prompt);
            while (true)
            {
                var line = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(line)) return -1;
                if (int.TryParse(line.Trim(), out int v)) return v;
                Console.Write("Valor inválido. Intente de nuevo: ");
            }
        }

        static double ReadDouble(string prompt)
        {
            Console.Write(prompt);
            while (true)
            {
                var line = Console.ReadLine();
                if (double.TryParse(line?.Trim(), out double v)) return v;
                Console.Write("Valor inválido. Intente de nuevo: ");
            }
        }
    }
}
