"C:\Program Files\Docker\Docker\resources\bin\docker" build -t humhum:production .
"C:\Program Files\Docker\Docker\resources\bin\docker" tag humhum:production registry.digitalocean.com/humhum-production-registry/humhum:production
"C:\Program Files\Docker\Docker\resources\bin\docker" push registry.digitalocean.com/humhum-production-registry/humhum:production
kubectl rollout restart -n default deployment humhum-production-app