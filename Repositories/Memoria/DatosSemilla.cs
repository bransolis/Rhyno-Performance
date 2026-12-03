using RhynoPerformance.Models.Entidades;

namespace RhynoPerformance.Repositories.Memoria
{
    // Datos quemados para probar los tres módulos.
    // Las fechas se calculan a partir de hoy, así la demo siempre se ve "al día".
    public static class DatosSemilla
    {
        public static void Cargar(MemoriaDb db)
        {
            var hoy = DateTime.Today;
            int diasDesdeLunes = ((int)hoy.DayOfWeek + 6) % 7;
            var lunesDeEstaSemana = hoy.AddDays(-diasDesdeLunes);

            // ---------- Entrenadores ----------
            db.Tabla<Entrenador>().AddRange(new[]
            {
                new Entrenador { Id = 1, Nombre = "Francini", Apellidos = "Cubillo", Correo = "coachfran@rhinofitness.cr", Telefono = "6039-5779",
                    Titulo = "Personal Trainer · Coach Fran", Color = "purple",
                    Especialidades = "Glúteos, Hipertrofia, Pérdida de grasa, Adulto mayor, Levantamiento olímpico, Evaluación con caliper" },
                new Entrenador { Id = 2, Nombre = "Franciny", Apellidos = "Trejos", Correo = "franciny.trejos@rhinofitness.cr", Telefono = "6286-0026",
                    Titulo = "Promotora de la salud física · Ciencias del Movimiento Humano, UNA", Color = "cyan",
                    Especialidades = "Fuerza, Rehabilitación cardiaca fase III, Movilidad, Adulto mayor, Rehabilitación de lesiones" },
                new Entrenador { Id = 3, Nombre = "Andrés", Apellidos = "Mora", Correo = "andres.mora@rhinofitness.cr", Telefono = "8811-2233",
                    Titulo = "Coach de Cross y Hyrox", Color = "orange",
                    Especialidades = "Cross, Hyrox, Acondicionamiento metabólico" }
            });

            // ---------- Clientes ----------
            db.Tabla<Cliente>().AddRange(new[]
            {
                new Cliente { Id = 1,  Nombre = "María", Apellidos = "Fernández Rojas", Correo = "maria.fernandez@gmail.com", Telefono = "8765-4321",
                    FechaNacimiento = new DateTime(1996, 4, 12), Membresia = TipoMembresia.Premium, EntrenadorId = 1,
                    FechaIngreso = hoy.AddMonths(-7), Objetivo = "Ganar fuerza y bajar el porcentaje de grasa" },
                new Cliente { Id = 2,  Nombre = "José Pablo", Apellidos = "Vargas Solís", Correo = "jpvargas@hotmail.com", Telefono = "8890-1122",
                    FechaNacimiento = new DateTime(1990, 9, 3), Membresia = TipoMembresia.Basico, EntrenadorId = 2,
                    FechaIngreso = hoy.AddMonths(-4), Objetivo = "Mejorar resistencia" },
                new Cliente { Id = 3,  Nombre = "Valeria", Apellidos = "Jiménez Mora", Correo = "vale.jimenez@gmail.com", Telefono = "7012-3344",
                    FechaNacimiento = new DateTime(1999, 1, 25), Membresia = TipoMembresia.Premium, EntrenadorId = 1,
                    FechaIngreso = hoy.AddMonths(-2), Objetivo = "Hipertrofia de tren inferior" },
                new Cliente { Id = 4,  Nombre = "Daniel", Apellidos = "Castro Araya", Correo = "dcastro@gmail.com", Telefono = "6123-4567",
                    FechaNacimiento = new DateTime(1987, 6, 30), Membresia = TipoMembresia.Basico, EntrenadorId = 3,
                    Estado = EstadoCliente.PagoPendiente, FechaIngreso = hoy.AddMonths(-10) },
                new Cliente { Id = 5,  Nombre = "Sofía", Apellidos = "Alvarado Quesada", Correo = "sofi.alvarado@gmail.com", Telefono = "8455-9900",
                    FechaNacimiento = new DateTime(2010, 2, 14), Membresia = TipoMembresia.Menor, EntrenadorId = 2,
                    FechaIngreso = hoy.AddMonths(-1), Objetivo = "Acondicionamiento general" },
                new Cliente { Id = 6,  Nombre = "Luis Diego", Apellidos = "Chaves Brenes", Correo = "ldchaves@yahoo.com", Telefono = "8301-7788",
                    FechaNacimiento = new DateTime(1993, 11, 8), Membresia = TipoMembresia.Premium, EntrenadorId = 3,
                    FechaIngreso = hoy.AddMonths(-5), Objetivo = "Prepararse para Hyrox" },
                new Cliente { Id = 7,  Nombre = "Ana Lucía", Apellidos = "Ramírez Soto", Correo = "analu.ramirez@gmail.com", Telefono = "7290-1010",
                    FechaNacimiento = new DateTime(1984, 3, 19), Membresia = TipoMembresia.Basico, EntrenadorId = 1,
                    Estado = EstadoCliente.Inactivo, FechaIngreso = hoy.AddMonths(-12) },
                new Cliente { Id = 8,  Nombre = "Carlos", Apellidos = "Méndez Ulate", Correo = "cmendez@gmail.com", Telefono = "8999-4545",
                    FechaNacimiento = new DateTime(1979, 8, 21), Membresia = TipoMembresia.Premium, EntrenadorId = 1,
                    FechaIngreso = hoy.AddMonths(-3), Objetivo = "Fortalecer rodilla y bajar de peso",
                    Observaciones = "Molestia en rodilla derecha: evitar impacto alto." },
                new Cliente { Id = 9,  Nombre = "Gabriela", Apellidos = "Rojas Picado", Correo = "gabyrojas@gmail.com", Telefono = "6077-8899",
                    FechaNacimiento = new DateTime(2001, 12, 2), Membresia = TipoMembresia.Basico, EntrenadorId = 2,
                    FechaIngreso = hoy.AddDays(-20) },
                new Cliente { Id = 10, Nombre = "Fernando", Apellidos = "Solano Vega", Correo = "fsolano@gmail.com", Telefono = "8642-1357",
                    FechaNacimiento = new DateTime(1995, 5, 5), Membresia = TipoMembresia.Premium, EntrenadorId = null,
                    FechaIngreso = hoy.AddDays(-3) }
            });

            // ---------- Ejercicios ----------
            int e = 1;
            Ejercicio Ej(string nombre, string grupo, string musculo, string equipo, Dificultad dif, int series, string reps, string instr) =>
                new()
                {
                    Id = e++,
                    Nombre = nombre,
                    GrupoMuscular = grupo,
                    MusculoObjetivo = musculo,
                    Equipo = equipo,
                    Dificultad = dif,
                    SeriesSugeridas = series,
                    RepeticionesSugeridas = reps,
                    Instrucciones = instr
                };

            db.Tabla<Ejercicio>().AddRange(new[]
            {
                Ej("Press de banca", "Pecho", "Pectoral mayor", "Barra", Dificultad.Intermedio, 4, "8-10", "Baje la barra al pecho controlando y empuje sin despegar la espalda del banco."),   // 1
                Ej("Press inclinado con mancuernas", "Pecho", "Pectoral superior", "Mancuernas", Dificultad.Intermedio, 3, "10-12", "Banco a 30°, codos a 45° del torso."),                     // 2
                Ej("Aperturas en máquina", "Pecho", "Pectoral mayor", "Máquina", Dificultad.Principiante, 3, "12-15", "Movimiento lento, aprieta al cerrar."),                              // 3
                Ej("Extensión de tríceps en polea", "Tríceps", "Tríceps braquial", "Polea", Dificultad.Principiante, 3, "12-15", "Codos fijos al costado."),                                // 4
                Ej("Fondos en banco", "Tríceps", "Tríceps braquial", "Banco", Dificultad.Principiante, 3, "10-12", "Baje hasta 90° de codo."),                                             // 5
                Ej("Sentadilla con barra", "Piernas", "Cuádriceps", "Barra", Dificultad.Intermedio, 4, "8-10", "Rodillas en línea con la punta del pie, espalda neutra."),                  // 6
                Ej("Peso muerto rumano", "Piernas", "Isquiotibiales", "Barra", Dificultad.Intermedio, 3, "10", "Cadera atrás, barra pegada a las piernas."),                                // 7
                Ej("Prensa de piernas", "Piernas", "Cuádriceps", "Máquina", Dificultad.Principiante, 3, "12", "No bloquee las rodillas arriba."),                                         // 8
                Ej("Hip thrust", "Glúteos", "Glúteo mayor", "Barra", Dificultad.Intermedio, 4, "10-12", "Mentón al pecho, pausa de 1 s arriba."),                                         // 9
                Ej("Press militar con mancuernas", "Hombros", "Deltoides anterior", "Mancuernas", Dificultad.Intermedio, 3, "10", "Core firme, no arquee la espalda."),                    // 10
                Ej("Elevaciones laterales", "Hombros", "Deltoides lateral", "Mancuernas", Dificultad.Principiante, 3, "12-15", "Suba hasta la altura del hombro."),                       // 11
                Ej("Jalón al pecho", "Espalda", "Dorsal ancho", "Polea", Dificultad.Principiante, 4, "10-12", "Lleve la barra a la parte alta del pecho."),                               // 12
                Ej("Remo con barra", "Espalda", "Dorsal y romboides", "Barra", Dificultad.Intermedio, 3, "10", "Torso a 45°, jale hacia el ombligo."),                                     // 13
                Ej("Dominadas asistidas", "Espalda", "Dorsal ancho", "Máquina", Dificultad.Intermedio, 3, "8", "Baje completo en cada repetición."),                                      // 14
                Ej("Curl de bíceps con barra", "Bíceps", "Bíceps braquial", "Barra", Dificultad.Principiante, 3, "10-12", "Sin balancear el cuerpo."),                                    // 15
                Ej("Curl martillo", "Bíceps", "Braquiorradial", "Mancuernas", Dificultad.Principiante, 3, "12", "Palmas mirándose entre sí."),                                            // 16
                Ej("Plancha", "Core", "Transverso abdominal", "Peso corporal", Dificultad.Principiante, 3, "45 s", "Cuerpo en línea recta, glúteos apretados."),                           // 17
                Ej("Crunch en polea", "Core", "Recto abdominal", "Polea", Dificultad.Intermedio, 3, "15", "Flexione el tronco, no la cadera."),                                           // 18
                Ej("Burpees", "Cardio", "Cuerpo completo", "Peso corporal", Dificultad.Avanzado, 4, "12", "Ritmo constante, aterrice suave."),                                            // 19
                Ej("Remo en ergómetro", "Cardio", "Cuerpo completo", "Remo", Dificultad.Intermedio, 1, "10 min", "Piernas, luego espalda, luego brazos."),                                // 20
                Ej("Wall balls", "Cuerpo completo", "Piernas y hombros", "Balón medicinal", Dificultad.Intermedio, 4, "15", "Sentadilla profunda y lanzamiento al objetivo.")           // 21
            });

            // ---------- Planes ----------
            int idSesion = 1, idItem = 1;
            SesionEjercicio It(int ejercicioId, int series, string reps, decimal? peso = null, int descanso = 60) =>
                new() { Id = idItem++, EjercicioId = ejercicioId, Series = series, Repeticiones = reps, PesoKg = peso, DescansoSeg = descanso };
            Sesion Se(string codigo, string nombre, DayOfWeek dia, params SesionEjercicio[] items) =>
                new() { Id = idSesion++, Codigo = codigo, Nombre = nombre, Dia = dia, Ejercicios = items.ToList() };

            var planMaria = new PlanEntrenamiento
            {
                Id = 1,
                ClienteId = 1,
                EntrenadorId = 1,
                Nombre = "Plan Fuerza — Fase 1",
                Objetivo = "Base de fuerza con énfasis en tren superior",
                FechaInicio = lunesDeEstaSemana.AddDays(-56),   // empezó hace 8 semanas
                Semanas = 20,
                Sesiones =
                {
                    Se("A", "Pecho y tríceps", DayOfWeek.Monday, It(1, 4, "8-10", 35, 90), It(2, 3, "10-12", 12), It(3, 3, "12-15", 25), It(4, 3, "12-15", 20)),
                    Se("B", "Piernas y hombros", DayOfWeek.Wednesday, It(6, 4, "8-10", 40, 120), It(7, 3, "10", 30), It(9, 4, "10-12", 50), It(10, 3, "10", 8), It(11, 3, "12-15", 4)),
                    Se("C", "Espalda y bíceps", DayOfWeek.Thursday, It(12, 4, "10-12", 35), It(13, 3, "10", 25), It(15, 3, "10-12", 15), It(16, 3, "12", 7)),
                    Se("D", "Core y cardio", DayOfWeek.Friday, It(17, 3, "45 s", null, 30), It(18, 3, "15", 15), It(20, 1, "10 min"), It(19, 4, "12", null, 45))
                }
            };

            var planValeria = new PlanEntrenamiento
            {
                Id = 2,
                ClienteId = 3,
                EntrenadorId = 1,
                Nombre = "Glúteo y pierna",
                Objetivo = "Hipertrofia de tren inferior",
                FechaInicio = lunesDeEstaSemana.AddDays(-7),
                Semanas = 10,
                Sesiones =
                {
                    Se("A", "Glúteo", DayOfWeek.Monday, It(9, 4, "10-12", 60), It(7, 3, "10", 35), It(8, 3, "12", 90)),
                    Se("B", "Tren superior", DayOfWeek.Wednesday, It(12, 3, "12", 30), It(10, 3, "10", 7), It(17, 3, "40 s")),
                    Se("C", "Pierna completa", DayOfWeek.Friday, It(6, 4, "8-10", 45), It(8, 3, "12", 100), It(9, 3, "12", 60))
                }
            };

            var planCarlos = new PlanEntrenamiento
            {
                Id = 3,
                ClienteId = 8,
                EntrenadorId = 1,
                Nombre = "Readaptación de rodilla",
                Objetivo = "Fortalecer sin impacto",
                FechaInicio = lunesDeEstaSemana.AddDays(-14),
                Semanas = 6,
                Sesiones =
                {
                    Se("A", "Pierna sin impacto", DayOfWeek.Tuesday, It(8, 3, "12", 60), It(9, 3, "12", 40), It(17, 3, "30 s")),
                    Se("B", "Tren superior", DayOfWeek.Friday, It(12, 3, "12", 30), It(2, 3, "12", 10), It(15, 3, "12", 12))
                }
            };

            var planJose = new PlanEntrenamiento
            {
                Id = 4,
                ClienteId = 2,
                EntrenadorId = 2,
                Nombre = "Resistencia general",
                FechaInicio = lunesDeEstaSemana.AddDays(-28),
                Semanas = 8,
                Sesiones =
                {
                    Se("A", "Circuito 1", DayOfWeek.Tuesday, It(20, 1, "10 min"), It(8, 3, "15", 70), It(12, 3, "15", 30)),
                    Se("B", "Circuito 2", DayOfWeek.Thursday, It(19, 3, "10"), It(21, 3, "15"), It(17, 3, "40 s"))
                }
            };

            db.Tabla<PlanEntrenamiento>().AddRange(new[] { planMaria, planValeria, planCarlos, planJose });

            // ---------- Entrenamientos completados (historial) ----------
            int idEnt = 1;
            void Historial(PlanEntrenamiento plan, params int[] fallas)
            {
                int n = 0;
                for (var d = plan.FechaInicio; d < hoy; d = d.AddDays(1))
                    foreach (var s in plan.SesionesDelDia(d.DayOfWeek))
                    {
                        n++;
                        if (fallas.Contains(n)) continue;   // sesiones que "no fue"
                        db.Tabla<EntrenamientoCompletado>().Add(new EntrenamientoCompletado
                        {
                            Id = idEnt++,
                            ClienteId = plan.ClienteId,
                            PlanId = plan.Id,
                            SesionId = s.Id,
                            Fecha = d,
                            EjerciciosHechos = s.Ejercicios.Select(x => x.Id).ToList()
                        });
                    }
            }
            Historial(planMaria, 3, 7, 14, 22, 27);   // algunas sesiones "no registradas" para que se vea el historial
            Historial(planValeria);
            Historial(planCarlos, 2);
            Historial(planJose, 1, 4, 5);

            // ---------- Mediciones ----------
            int idMed = 1;
            void Med(int cliente, int diasAtras, decimal peso, decimal? grasa, decimal? cintura, string? notas = null) =>
                db.Tabla<Medicion>().Add(new Medicion
                {
                    Id = idMed++,
                    ClienteId = cliente,
                    Fecha = hoy.AddDays(-diasAtras),
                    PesoKg = peso,
                    GrasaPct = grasa,
                    CinturaCm = cintura,
                    Notas = notas,
                    EntrenadorId = 1
                });

            Med(1, 70, 72.4m, 29.5m, 82.0m, "Evaluación inicial con caliper");
            Med(1, 56, 71.8m, 29.0m, 81.2m);
            Med(1, 42, 71.1m, 28.4m, 80.5m);
            Med(1, 28, 70.6m, 27.9m, 79.6m);
            Med(1, 14, 70.1m, 27.2m, 79.0m);
            Med(1, 2, 69.8m, 26.8m, 78.5m, "Buen avance, subir cargas en sentadilla");
            Med(3, 30, 61.0m, 24.0m, 70.0m, "Evaluación inicial");
            Med(3, 5, 61.6m, 23.4m, 69.5m);
            Med(8, 21, 94.2m, 31.0m, 104.0m, "Evaluación inicial");
            Med(8, 7, 93.0m, 30.4m, 102.5m);
        }
    }
}