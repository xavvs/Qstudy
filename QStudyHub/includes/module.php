<?php
declare(strict_types=1);

require_once __DIR__ . '/layout.php';

function module_user(): array
{
	return require_auth();
}

function module_id(string $key): int
{
	$value = filter_input(INPUT_GET, $key, FILTER_VALIDATE_INT);
	return $value !== false && $value !== null ? $value : 0;
}

function module_post_id(): int
{
	$value = filter_input(INPUT_POST, 'id', FILTER_VALIDATE_INT);
	return $value !== false && $value !== null ? $value : 0;
}

function module_redirect(string $path): never
{
	redirect($path);
}

function module_date(string $value): string
{
	$date = DateTimeImmutable::createFromFormat('Y-m-d', $value);
	return $date ? $date->format('Y-m-d') : '';
}

function module_datetime(string $value): ?string
{
	$date = DateTimeImmutable::createFromFormat('Y-m-d H:i', $value);
	return $date ? $date->format('Y-m-d H:i:s') : null;
}

function module_flash_errors(array $errors): void
{
	if ($errors) flash('module_errors', implode(' ', $errors));
}
