import java.util.Properties

plugins { base }

val local = Properties().apply {
    val file = rootProject.file("local.properties")
    if (file.exists()) file.inputStream().use { load(it) }
}
val dotnet = local.getProperty("dotnet.path", "dotnet")
val configuration = providers.gradleProperty("configuration").orElse("Debug")
val rid = providers.gradleProperty("androidRid").orElse("android-arm64")
val projectFile = "src/Kompania.Android/Kompania.Android.csproj"

fun dotnetCommand(verb: String): List<String> = buildList {
    addAll(listOf(dotnet, verb, projectFile, "-c", configuration.get(), "-p:RuntimeIdentifier=${rid.get()}"))
    local.getProperty("sdk.dir")?.let { add("-p:AndroidSdkDirectory=$it") }
    local.getProperty("java.home")?.let { add("-p:JavaSdkDirectory=$it") }
}

tasks.register<Exec>("buildApk") {
    group = "Kompania"
    description = "Build the .NET Android APK (not a Gradle/Java port)."
    commandLine(dotnetCommand("build"))
}
tasks.register<Exec>("publishApk") {
    group = "Kompania"
    description = "Publish an installable .NET Android APK."
    commandLine(dotnetCommand("publish"))
}
tasks.register<Exec>("installApk") {
    group = "Kompania"
    description = "Build and install on an adb-connected device."
    commandLine(dotnetCommand("build") + listOf("-t:Install") +
        providers.gradleProperty("adbSerial").orNull?.let { listOf("-p:AdbTarget=-s $it") }.orEmpty())
}
tasks.register<Exec>("testCore") {
    group = "verification"
    commandLine(dotnet, "test", "tests/Kompania.Core.Tests/Kompania.Core.Tests.csproj")
}
tasks.named("build") { dependsOn("buildApk") }
