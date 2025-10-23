"C:\Program Files\Docker\Docker\resources\bin\docker" build -t production .
"C:\Program Files\Docker\Docker\resources\bin\docker" tag production mcoder32/humhum-production-registry:production
"C:\Program Files\Docker\Docker\resources\bin\docker" push mcoder32/humhum-production-registry:production