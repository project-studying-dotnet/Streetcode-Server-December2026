// Streetcode API pipeline for the course Jenkins (#36). Runs alongside the
// GitHub Actions workflows, does not replace them.
//
// Job, trigger (SCM polling of `dev`) and agent are defined in
// deploy/ansible/roles/jenkins/templates/casc.yaml.j2. Every stage runs on the
// host agent labelled "docker"; .NET steps run inside the SDK container.
//
// Also builds the client image (deploy/eb/web) and deploys both to Elastic
// Beanstalk (deploy/eb/cloudformation, see deploy/eb/README.md).

pipeline {
  agent { label 'docker' }

  options {
    timestamps()
    timeout(time: 30, unit: 'MINUTES')
    disableConcurrentBuilds()
    buildDiscarder(logRotator(numToKeepStr: '20'))
  }

  environment {
    // Same SDK as the build stage of the API Dockerfile
    DOTNET_SDK_IMAGE = 'mcr.microsoft.com/dotnet/sdk:10.0'
    IMAGE = "streetcode-api:ci-${env.BUILD_NUMBER}"
    WEB_IMAGE = "streetcode-web:ci-${env.BUILD_NUMBER}"
    // Client branch baked into the web image
    CLIENT_REF = 'main'
    // 'true' pushes to ECR and deploys to EB with the VM's instance role
    // (streetcode-jenkins). 'false' stops at the images, e.g. while the
    // staging stack is down (deploy/eb/README.md).
    EB_DEPLOY = 'true'
  }

  stages {
    stage('Build and test') {
      agent {
        docker {
          image "${DOTNET_SDK_IMAGE}"
          reuseNode true
        }
      }
      environment {
        // The container runs as the agent uid, which has no home inside it
        HOME = "${env.WORKSPACE}/.home"
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        DOTNET_NOLOGO = '1'
        NUGET_PACKAGES = "${env.WORKSPACE}/.nuget"
      }
      steps {
        sh 'dotnet build Streetcode/Streetcode.sln -c Release'
        sh 'dotnet test Streetcode/Streetcode.sln -c Release --no-build --logger trx --results-directory TestResults'
      }
    }

    stage('Docker image') {
      steps {
        sh 'docker build --pull -t "$IMAGE" .'
      }
    }

    stage('Web image') {
      steps {
        sh 'docker build --pull --build-arg CLIENT_REF="$CLIENT_REF" -t "$WEB_IMAGE" deploy/eb/web'
      }
    }

    stage('Trivy scan') {
      steps {
        // Full HIGH/CRITICAL report as an artifact
        sh 'trivy image --no-progress --scanners vuln --severity HIGH,CRITICAL --format table --output trivy-report.txt "$IMAGE"'
        sh 'trivy image --no-progress --scanners vuln --severity HIGH,CRITICAL --format table --output trivy-report-web.txt "$WEB_IMAGE"'
        script {
          // Gate: fixable CRITICAL findings mark the build UNSTABLE (yellow),
          // not FAILED, until the .NET 6 base image is upgraded (#9).
          def critical = sh(
            returnStatus: true,
            script: 'trivy image --no-progress --scanners vuln --severity CRITICAL --ignore-unfixed --exit-code 1 --format table "$IMAGE"'
          )
          if (critical != 0) {
            unstable('Trivy: fixable CRITICAL vulnerabilities in the image, see trivy-report.txt')
          }
          // The web image has no legacy base: fixable CRITICAL fails the build
          sh 'trivy image --no-progress --scanners vuln --severity CRITICAL --ignore-unfixed --exit-code 1 --format table "$WEB_IMAGE"'
        }
      }
    }

    // Push to ECR and roll out to Elastic Beanstalk with the VM's instance
    // role. The tag ties the images to this build and commit.
    stage('Deploy to Elastic Beanstalk') {
      when { environment name: 'EB_DEPLOY', value: 'true' }
      steps {
        sh 'deploy/eb/jenkins-deploy.sh "$IMAGE" "$WEB_IMAGE" "${BUILD_NUMBER}-$(git rev-parse --short=7 HEAD)"'
      }
    }
  }

  post {
    always {
      archiveArtifacts artifacts: 'trivy-report*.txt, TestResults/**', allowEmptyArchive: true, fingerprint: true
      sh 'docker image rm -f "$IMAGE" "$WEB_IMAGE" || true'
      chuckNorris()
      cleanWs()
    }
  }
}
