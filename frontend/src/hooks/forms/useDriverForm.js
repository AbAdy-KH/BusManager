import { useState, useEffect } from 'react';
import { useLanguage } from '../../context/useLanguage';
import { createDriver, updateDriver, fetchDriverById } from '../../services/driverService';

export function useDriverForm({ isOpen, driver, onSuccess, onClose }) {
  const { t } = useLanguage();
  const isEdit = !!driver;

  const [name, setName] = useState('');
  const [licenseNumber, setLicenseNumber] = useState('');
  const [email, setEmail] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!isOpen) return;
    setError(null);
    setPassword('');

    if (isEdit) {
      const id = driver.driverId || driver.id;
      setName(driver.name || '');
      setLicenseNumber(driver.licenseNumber || '');
      setEmail(driver.email || '');
      setPhoneNumber(driver.phoneNumber || '');

      if (id && (driver.email === undefined || driver.phoneNumber === undefined)) {
        fetchDriverById(id)
          .then((full) => {
            if (full) {
              setName(full.name || '');
              setLicenseNumber(full.licenseNumber || '');
              setEmail(full.email || '');
              setPhoneNumber(full.phoneNumber || '');
            }
          })
          .catch(() => {
            setError(t.driverLoadError || 'Failed to load driver data');
          });
      }
    } else {
      setName('');
      setLicenseNumber('');
      setEmail('');
      setPhoneNumber('');
    }
  }, [isOpen, driver, isEdit, t]);

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (!name.trim()) {
      setError(t.driverNameRequired || 'Driver name is required.');
      return;
    }
    if (!licenseNumber.trim()) {
      setError(t.licenseNumberRequired || 'License number is required.');
      return;
    }
    if (!email.trim()) {
      setError(t.driverEmailRequired || 'Driver email is required.');
      return;
    }

    const trimmedPassword = password.trim();
    if (!isEdit || trimmedPassword.length > 0) {
      if (trimmedPassword.length < 6 || !/\d/.test(trimmedPassword)) {
        setError(
          t.driverPasswordRequired ||
            'Password is required (at least 6 characters with a number).'
        );
        return;
      }
    }

    setSubmitting(true);
    setError(null);

    const payload = {
      name: name.trim(),
      licenseNumber: licenseNumber.trim(),
      email: email.trim(),
      phoneNumber: phoneNumber.trim() || null,
      password: trimmedPassword || null,
    };

    try {
      if (isEdit) {
        const id = driver.driverId || driver.id;
        await updateDriver(id, payload);
      } else {
        await createDriver(payload);
      }
      onSuccess?.();
      onClose?.();
    } catch (err) {
      setError(err.message || 'Failed to save driver');
    } finally {
      setSubmitting(false);
    }
  };

  return {
    t,
    isEdit,
    name,
    setName,
    licenseNumber,
    setLicenseNumber,
    email,
    setEmail,
    phoneNumber,
    setPhoneNumber,
    password,
    setPassword,
    submitting,
    error,
    handleSubmit,
  };
}
