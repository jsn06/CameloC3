using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls; // Adicionado por segurança
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace TrabalhoC3Camel
{
    public partial class MainWindow : Window
    {
        // Define o material do camelo (Marrom)
        private Material camelMaterial = new DiffuseMaterial(new SolidColorBrush(Colors.SandyBrown));

        public MainWindow()
        {
            InitializeComponent();

            // Instanciar 4 camelos na cena, animando-os em círculo
            Model3DGroup carousel = new Model3DGroup();

            double radius = 15.0;

            // Cria 4 camelos, rotaciona e posiciona cada um
            for (int i = 0; i < 4; i++)
            {
                // Cria o camelo com um deslocamento de tempo na animação
                Model3DGroup camel = CreateCamelWithAnimation(i * 0.5);

                // --- ORIENTAÇÃO LOCAL: faz a "frente" do camelo (+Z local) apontar tangencialmente ---
                // Rotação fixa do modelo para que a frente local fique 90° em relação ao raio
                AxisAngleRotation3D localYaw = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 90.0);
                camel.Transform = new RotateTransform3D(localYaw);

                // --- POSICIONAMENTO: translate para a borda e rotação inicial em torno do centro ---
                double angleDeg = i * 90.0; // 0, 90, 180, 270
                AxisAngleRotation3D initialRotation = new AxisAngleRotation3D(new Vector3D(0, 1, 0), angleDeg);

                Transform3DGroup positionTransform = new Transform3DGroup();
                // Primeiro afasta o camelo (no eixo local Z), depois rotaciona ao redor do centro
                positionTransform.Children.Add(new TranslateTransform3D(0, 0, -radius));
                positionTransform.Children.Add(new RotateTransform3D(initialRotation));

                Model3DGroup camelContainer = new Model3DGroup();
                camelContainer.Children.Add(camel);
                camelContainer.Transform = positionTransform;

                carousel.Children.Add(camelContainer);
            }

            // Animação global do carrossel (os camelos girando em torno do centro)
            AxisAngleRotation3D globalRotation = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);
            RotateTransform3D globalTransform = new RotateTransform3D(globalRotation);
            carousel.Transform = globalTransform;

            // Invertido para sentido horário: 0 -> -360
            DoubleAnimation rotAnim = new DoubleAnimation(0, -360, new Duration(TimeSpan.FromSeconds(20)));
            rotAnim.RepeatBehavior = RepeatBehavior.Forever;
            globalRotation.BeginAnimation(AxisAngleRotation3D.AngleProperty, rotAnim);

            // Adiciona o carrossel ao grupo principal definido no XAML
            WorldGroup.Children.Add(carousel);
        }

        // --- MÉTODOS DE CONSTRUÇÃO HIERÁRQUICA ---

        private Model3DGroup CreateCamelWithAnimation(double timeOffset)
        {
            Model3DGroup camelGroup = new Model3DGroup();

            // 1. Corpo (Torso)
            GeometryModel3D torso = GetCube(2.0, 1.5, 3.5); // Largura, Altura, Comprimento
            Translate(torso, 0, 4.5, 0); // Sobe o corpo (centro em y=4.5)
            camelGroup.Children.Add(torso);

            // --- CORCOVAS (duas) ---
            // Posicionadas sobre o torso (ajustadas para topo do torso)
            GeometryModel3D hump1 = GetCube(1.0, 0.6, 1.0);
            // torso top = 4.5 + 1.5/2 = 5.25 ; hump height/2 = 0.3 => center Y = 5.25 + 0.3 = 5.55
            Translate(hump1, 0, 5.55, 0.6); // corcova mais à frente
            camelGroup.Children.Add(hump1);

            GeometryModel3D hump2 = GetCube(0.9, 0.6, 1.0);
            Translate(hump2, 0, 5.55, -0.6); // corcova mais atrás
            camelGroup.Children.Add(hump2);

            // --- PESCOÇO e CABEÇA (agora conectados em hierarquia) ---
            // Neck dimensions: height = 1.0 -> half = 0.5
            // Torso top Y = 5.25 -> neck center Y = 5.25 + 0.5 = 5.75
            GeometryModel3D neck = GetCube(0.6, 1.0, 0.8); // largura, altura, profundidade
            Translate(neck, 0, 5.75, 1.2); // centro do pescoço colocado sobre o torso e deslocado à frente

            Model3DGroup neckGroup = new Model3DGroup();
            neckGroup.Children.Add(neck);

            // Cabeça (head) colocada como filha do pescoço, com transformação relativa ao center do pescoço
            Model3DGroup headGroup = new Model3DGroup();
            GeometryModel3D headGeo = GetCube(0.8, 1.0, 1.5);
            // headGeo localizado em origem do headGroup
            headGroup.Children.Add(headGeo);

            // Animação da Cabeça (rotaciona localmente em X)
            AxisAngleRotation3D headRot = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            Transform3DGroup headTransform = new Transform3DGroup();
            headTransform.Children.Add(new RotateTransform3D(headRot, new Point3D(0, 0, 0)));
            // Ajustei a posição da cabeça para ficar no topo do pescoço
            headTransform.Children.Add(new TranslateTransform3D(0, 6.2, 2.3));
            headGroup.Transform = headTransform;
            camelGroup.Children.Add(headGroup);

            // Aplica animação na cabeça
            ApplyAnimation(headRot, -5, 5, 2, timeOffset);

            // 3. Pernas
            // Variáveis para guardar as rotações (para animar)
            AxisAngleRotation3D hipFL, kneeFL, hipFR, kneeFR, hipRL, kneeRL, hipRR, kneeRR;

            // Perna Frontal Esquerda
            var legFL = CreateLeg(out hipFL, out kneeFL);
            PositionLeg(legFL, -0.8, 4.0, 1.5);
            camelGroup.Children.Add(legFL);

            // Perna Frontal Direita
            var legFR = CreateLeg(out hipFR, out kneeFR);
            PositionLeg(legFR, 0.8, 4.0, 1.5);
            camelGroup.Children.Add(legFR);

            // Perna Traseira Esquerda
            var legRL = CreateLeg(out hipRL, out kneeRL);
            PositionLeg(legRL, -0.8, 4.0, -1.5);
            camelGroup.Children.Add(legRL);

            // Perna Traseira Direita
            var legRR = CreateLeg(out hipRR, out kneeRR);
            PositionLeg(legRR, 0.8, 4.0, -1.5);
            camelGroup.Children.Add(legRR);

            // --- ANIMAÇÃO DE JUNTA (Walking Cycle) ---
            ApplyAnimation(hipFL, -20, 20, 1, timeOffset);
            ApplyAnimation(kneeFL, 0, 30, 1, timeOffset + 0.5);

            ApplyAnimation(hipRR, -20, 20, 1, timeOffset);
            ApplyAnimation(kneeRR, 0, 30, 1, timeOffset + 0.5);

            ApplyAnimation(hipFR, 20, -20, 1, timeOffset);
            ApplyAnimation(kneeFR, 0, 30, 1, timeOffset);

            ApplyAnimation(hipRL, 20, -20, 1, timeOffset);
            ApplyAnimation(kneeRL, 0, 30, 1, timeOffset);

            return camelGroup;
        }

        // Cria uma perna completa e retorna as rotações (hip e knee) via parâmetro 'out'
        private Model3DGroup CreateLeg(out AxisAngleRotation3D hipRot, out AxisAngleRotation3D kneeRot)
        {
            Model3DGroup legGroup = new Model3DGroup();

            // Coxa (Thigh)
            GeometryModel3D thigh = GetCube(0.6, 1.8, 0.6);
            Translate(thigh, 0, -0.9, 0);
            legGroup.Children.Add(thigh);

            // Grupo da Perna Inferior (Canela + Pé)
            Model3DGroup lowerLegGroup = new Model3DGroup();

            // Canela (Shin)
            GeometryModel3D shin = GetCube(0.5, 1.5, 0.5);
            Translate(shin, 0, -0.75, 0);
            lowerLegGroup.Children.Add(shin);

            // Pé (Foot)
            GeometryModel3D foot = GetCube(0.6, 0.4, 0.8);
            Translate(foot, 0, -1.6, 0.2);
            lowerLegGroup.Children.Add(foot);

            // Transformação do Joelho
            kneeRot = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            Transform3DGroup kneeTransform = new Transform3DGroup();
            kneeTransform.Children.Add(new RotateTransform3D(kneeRot, new Point3D(0, 0, 0)));
            kneeTransform.Children.Add(new TranslateTransform3D(0, -1.8, 0));
            lowerLegGroup.Transform = kneeTransform;

            legGroup.Children.Add(lowerLegGroup);

            // Transformação do Quadril
            hipRot = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            Transform3DGroup hipTransform = new Transform3DGroup();
            hipTransform.Children.Add(new RotateTransform3D(hipRot, new Point3D(0, 0, 0)));
            legGroup.Transform = hipTransform;

            return legGroup;
        }

        private void PositionLeg(Model3DGroup leg, double x, double y, double z)
        {
            if (leg.Transform is Transform3DGroup group)
            {
                group.Children.Add(new TranslateTransform3D(x, y, z));
            }
        }

        private void ApplyAnimation(AxisAngleRotation3D target, double from, double to, double durationSec, double beginTime)
        {
            DoubleAnimation anim = new DoubleAnimation(from, to, new Duration(TimeSpan.FromSeconds(durationSec)));
            anim.AutoReverse = true;
            anim.RepeatBehavior = RepeatBehavior.Forever;
            anim.BeginTime = TimeSpan.FromSeconds(beginTime);
            target.BeginAnimation(AxisAngleRotation3D.AngleProperty, anim);
        }

        // --- HELPER DE GEOMETRIA (CUBOS) ---
        private GeometryModel3D GetCube(double xSize, double ySize, double zSize)
        {
            MeshGeometry3D mesh = new MeshGeometry3D();
            Point3D[] p = {
                new Point3D(-0.5, -0.5, 0.5), new Point3D(0.5, -0.5, 0.5), new Point3D(0.5, 0.5, 0.5), new Point3D(-0.5, 0.5, 0.5),
                new Point3D(-0.5, -0.5, -0.5), new Point3D(0.5, -0.5, -0.5), new Point3D(0.5, 0.5, -0.5), new Point3D(-0.5, 0.5, -0.5)
            };
            for (int i = 0; i < p.Length; i++) p[i] = new Point3D(p[i].X * xSize, p[i].Y * ySize, p[i].Z * zSize);
            mesh.Positions = new Point3DCollection(p);
            int[] indices = {
                0,1,2, 0,2,3,
                1,5,6, 1,6,2,
                5,4,7, 5,7,6,
                4,0,3, 4,3,7,
                3,2,6, 3,6,7,
                4,5,1, 4,1,0
            };
            mesh.TriangleIndices = new Int32Collection(indices);
            GeometryModel3D model = new GeometryModel3D(mesh, camelMaterial);
            model.BackMaterial = camelMaterial;
            return model;
        }

        private void Translate(GeometryModel3D model, double x, double y, double z)
        {
            model.Transform = new TranslateTransform3D(x, y, z);
        }
    }
}