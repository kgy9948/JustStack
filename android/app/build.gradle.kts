import java.util.Properties

plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "com.namulabs.stacknow"
    compileSdk = 35
    defaultConfig {
        applicationId = "com.namulabs.stacknow"
        minSdk = 26
        targetSdk = 35
        versionCode = 5
        versionName = "1.4.0"
    }
    // 배포 키: android/signing/keystore.properties + release.jks (저장소에 넣지 말 것 · 잃어버리면 업데이트 불가). 없으면 debug 키
    val ksFile = rootProject.file("signing/keystore.properties")
    val ks = Properties().apply { if (ksFile.exists()) ksFile.inputStream().use { load(it) } }
    signingConfigs {
        if (ksFile.exists()) create("release") {
            storeFile = rootProject.file("signing/" + ks.getProperty("storeFile"))
            storePassword = ks.getProperty("storePassword"); keyAlias = ks.getProperty("keyAlias"); keyPassword = ks.getProperty("keyPassword")
        }
    }
    buildTypes {
        release {
            isMinifyEnabled = true; isShrinkResources = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"))
            signingConfig = signingConfigs.findByName("release") ?: signingConfigs.getByName("debug")
        }
    }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    kotlinOptions { jvmTarget = "17" }
    buildFeatures { buildConfig = true }
    testOptions { unitTests { isIncludeAndroidResources = true; all { it.systemProperty("sn.shots", System.getenv("SN_SHOTS") ?: ""); it.maxHeapSize = "1g" } } }
    // 영어 문구는 PC 판과 같은 파일을 씀
    sourceSets.getByName("main").assets.srcDir(layout.buildDirectory.dir("i18n"))
}
val i18n = tasks.register<Copy>("copyI18n") { from("../../src/i18n_en.tsv", "../../src/shop.tsv"); into(layout.buildDirectory.dir("i18n")) }
tasks.named("preBuild") { dependsOn(i18n) }

dependencies {
    testImplementation("junit:junit:4.13.2")
    testImplementation("org.robolectric:robolectric:4.14.1")
}
