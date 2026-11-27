using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assertions;

namespace Rhodes.Editor {
    public static class ProjectBuilder {
        [MenuItem("Rhodes/Build Windows Playtest")]
        public static void Build() {
            try {
                Configure();Verify();
                Directory.CreateDirectory("Assets/Scenes");
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene,"Assets/Scenes/Prologue.unity");
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Prologue.unity",true)};
                Directory.CreateDirectory("Builds/Windows");
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=new[]{"Assets/Scenes/Prologue.unity"},locationPathName="Builds/Windows/RhodesCastlevania.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
                if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
                File.Copy("Assets/ThirdParty/Spine/LICENSE.txt","Builds/Windows/SpineRuntime-LICENSE.txt",true);
                Debug.Log("RHODES_BUILD_SUCCESS "+report.summary.totalSize+" bytes");
                if(Application.isBatchMode)EditorApplication.Exit(0);
            } catch(Exception e) {Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
        }
        static void Configure() {
            PlayerSettings.companyName="Rhodes Fan Project";PlayerSettings.productName="终末回廊 / Rhodes Castlevania";
            PlayerSettings.bundleVersion="0.7";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
            PlayerSettings.colorSpace=ColorSpace.Gamma;PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
            PlayerSettings.stripEngineCode=false;
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone,ApiCompatibilityLevel.NET_Standard_2_0);
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("layers");
            string[] names={"Terrain","OneWay","Player","Enemy","Effects","Barrel","Portrait"};
            for(int i=0;i<names.Length;i++)layers.GetArrayElementAtIndex(6+i).stringValue=names[i];
            tags.ApplyModifiedProperties();
            foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources"})) {
                string path=AssetDatabase.GUIDToAssetPath(guid);var imp=(TextureImporter)AssetImporter.GetAtPath(path);
                if(imp==null)continue;
                imp.textureType=TextureImporterType.Default;imp.mipmapEnabled=false;imp.alphaIsTransparency=!path.Contains("/Models/");
                imp.maxTextureSize=2048;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
                if(path.Contains("/V4/")){imp.npotScale=TextureImporterNPOTScale.None;imp.filterMode=path.Contains("projectile-atlas")?FilterMode.Bilinear:FilterMode.Point;imp.wrapMode=TextureWrapMode.Clamp;imp.SaveAndReimport();}
            }
            // Resources references a shader explicitly, ensuring the custom mesh
            // bridge's shader is included even with an intentionally empty scene.
            var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var list=graphics.FindProperty("m_AlwaysIncludedShaders");
            foreach(string shader in new[]{"Rhodes/SpineStraight","Sprites/Default"}) {
                var value=Shader.Find(shader);bool exists=false;
                for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).objectReferenceValue==value)exists=true;
                if(!exists){list.arraySize++;list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue=value;}
            }
            graphics.ApplyModifiedProperties();AssetDatabase.SaveAssets();
        }
        [MenuItem("Rhodes/Verify Data and Combat")]
        public static void Verify() {
            void Equal(float expected,float actual,string what){if(Mathf.Abs(expected-actual)>.01f)throw new Exception(what+": expected "+expected+", got "+actual);}
            Equal(613,CombatRules.Damage(713,100,0,DamageKind.Physical),"physical subtraction");
            Equal(0,CombatRules.Damage(540,800,0,DamageKind.Physical),"armor floor");
            Equal(322.5f,CombatRules.Damage(645,800,50,DamageKind.Arts),"percentage resistance");
            Equal(645,CombatRules.Damage(645,800,50,DamageKind.True),"true ignores both resistances");
            Equal(645,CombatRules.Damage(645,800,50,DamageKind.Elemental),"elemental maps to true damage");
            Equal(180,CombatRules.Damage(200,397,10,DamageKind.Arts),"incoming arts uses same formula");
            var data=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Data/catalog").text);
            Assert.AreEqual(7,data.operators.Length);Assert.AreEqual(7,data.enemies.Length);
            foreach(var op in data.operators) {
                Assert.AreEqual(2,op.talents.Length);Assert.AreEqual(3,op.skills.Length);
                foreach(var skill in op.skills) {
                    var clock=new SkillClock(skill);float initial=clock.Sp;
                    clock.Tick(1);
                    Equal(skill.attackRecovery?initial:Mathf.Min(skill.cost*Mathf.Max(1,skill.charges),initial+1),clock.Sp,"recovery mode");
                    clock.Gain(9999);Assert.IsTrue(clock.Ready);Assert.IsTrue(clock.Use());
                    float sp=clock.Sp;
                    if(skill.duration>0){clock.Tick(skill.duration*.5f);Equal(sp,clock.Sp,"no recovery during duration");Assert.IsTrue(clock.Active);clock.Tick(skill.duration);Assert.IsFalse(clock.Active);}
                }
                var model=PrtsModel.Load(op.id);Assert.IsTrue(model.Animations.Count>0);
                Debug.Log("MODEL_OK "+op.id+" / Spine "+model.Version+" / "+string.Join(", ",System.Linq.Enumerable.Select(model.Animations,a=>a.Name)));
            }
            foreach(var enemy in data.enemies){var model=PrtsModel.Load(enemy.id);Assert.IsTrue(model.Animations.Count>0);Debug.Log("MODEL_OK "+enemy.id+" / "+string.Join(", ",System.Linq.Enumerable.Select(model.Animations,a=>a.Name)));}
            Assert.IsTrue(PrtsModel.Load("token_10009_weedy_cannon").Animations.Count>0);
            var three=new SkillClock(data.operators[2].skills[1]);three.Gain(999);Equal(15,three.Sp,"three-charge cap");three.Use();Equal(10,three.Sp,"one charge consumed");
            var attackClock=new SkillClock(data.operators[0].skills[0]);attackClock.Attack();Equal(1,attackClock.Sp,"attack recovery one point");
            Debug.Log("RHODES_VERIFICATION_SUCCESS: formulas, incoming damage, clocks, charge cap, 12 original Spine models.");
        }
    }
}

